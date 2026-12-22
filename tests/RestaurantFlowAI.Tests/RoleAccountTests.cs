using System.Security.Cryptography;
using RestaurantFlowAI.Business;
using RestaurantFlowAI.Domain;

namespace RestaurantFlowAI.Tests;

public sealed class RoleAccountTests
{
    [Fact]
    public async Task AcademicAccountsAndWorkspaceStayBoundToTheDemoAfterRestart()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"RestaurantFlowAI-Demo-{Guid.NewGuid():N}");
        string[] passwords = ["deneme-a", "deneme-b", "deneme-c"];
        try
        {
            var first = new AcademicDemo(directory);
            Assert.False(first.IsAvailable);
            first.Provision(passwords[0], passwords[1], passwords[2]);
            Assert.True(first.IsAvailable);
            using (var administrator = await first.Accounts.SignInAsync(StaffRole.Administrator, "yonetici", passwords[0]))
                administrator.OpenWorkspace().Tables.Create(91, 4);

            var restarted = new AcademicDemo(directory);
            using var waiter = await restarted.Accounts.SignInAsync(StaffRole.Waiter, "garson", passwords[1]);
            using var cook = await restarted.Accounts.SignInAsync(StaffRole.Cook, "asci", passwords[2]);
            Assert.True(waiter.IsAcademicDemo);
            Assert.Contains(waiter.OpenWorkspace().Tables.List(), table => table.TableNumber == 91);
            Assert.Throws<BusinessException>(() => waiter.OpenWorkspace().Tables.Delete(1));
            Assert.Empty(cook.OpenWorkspace().Kitchen.Tickets());
            Assert.Throws<BusinessException>(() => cook.OpenWorkspace().Payments.Bill(1));

            var permanent = new RoleAccounts(Path.Combine(directory, "permanent.json"));
            Assert.Throws<BusinessException>(() => permanent.Initialize(passwords[0], passwords[1], passwords[2]));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task FixedRolesEnforcePermissionsThroughTheCompleteWorkflow()
    {
        using var database = new TestDatabase();
        string path = Path.Combine(Path.GetTempPath(), $"RestaurantFlowAI-{Guid.NewGuid():N}.json");
        string[] passwords = Enum.GetValues<StaffRole>().Select(_ => Convert.ToHexString(RandomNumberGenerator.GetBytes(16))).ToArray();
        var accounts = new RoleAccounts(path);
        try
        {
            await Assert.ThrowsAsync<BusinessException>(() => accounts.SignInAsync(StaffRole.Administrator, "yonetici", passwords[0]));
            Assert.Throws<BusinessException>(() => accounts.Initialize(passwords[0], passwords[0], passwords[2]));
            accounts.Initialize(passwords[0], passwords[1], passwords[2]);
            Assert.Throws<BusinessException>(() => accounts.Initialize(passwords[0], passwords[1], passwords[2]));
            foreach (var secret in passwords) Assert.DoesNotContain(secret, File.ReadAllText(path), StringComparison.Ordinal);
            await Assert.ThrowsAsync<BusinessException>(() => accounts.SignInAsync(StaffRole.Waiter, "garson", passwords[0]));
            await Assert.ThrowsAsync<BusinessException>(() => accounts.SignInAsync(StaffRole.Administrator, "garson", passwords[1]));
            await Assert.ThrowsAsync<BusinessException>(() => accounts.SignInAsync(StaffRole.Waiter, "eski-hesap", passwords[1]));

            using var waiter = await accounts.SignInAsync(StaffRole.Waiter, "garson", passwords[1]);
            var sales = waiter.OpenWorkspace(database.Open);
            Assert.Throws<BusinessException>(() => sales.Dashboard.Get());
            Assert.Throws<BusinessException>(() => sales.Forecasts.ForecastDemo());
            Assert.Throws<BusinessException>(() => sales.Products.SetPrice(1, 100m));
            Assert.Throws<BusinessException>(() => sales.Tables.Delete(1));
            var products = sales.Products.List().Where(p => p.CanOrder).Take(2).ToArray();
            var table = sales.Tables.Available().First();
            var draft = products.Select((p, i) => new OrderLineDto(0, p.Id, p.Name, i + 2, p.Price)).ToArray();
            Assert.Throws<BusinessException>(() => sales.Orders.Send(table.Id, []));
            Assert.Throws<BusinessException>(() => sales.Orders.Send(table.Id, [draft[0] with { Quantity = 0 }]));
            Assert.Throws<BusinessException>(() => sales.Orders.Send(table.Id, [draft[0] with { UnitPrice = 0.01m }]));
            int id = sales.Orders.Send(table.Id, draft);
            Assert.Throws<BusinessException>(() => sales.Orders.Send(table.Id, draft));
            Assert.Throws<BusinessException>(() => sales.Kitchen.Start(id));
            Assert.Throws<BusinessException>(() => sales.Payments.Pay(id, PaymentMethod.Card));
            var line = sales.Orders.Get(id).Items[0];
            sales.Orders.ChangeQuantity(id, line.Id, 4);
            decimal total = products[0].Price * 4 + products[1].Price * 3;
            Assert.Equal(total, sales.Orders.Get(id).Total);
            waiter.Dispose();
            Assert.Throws<BusinessException>(() => sales.Orders.Get(id));
            Assert.Throws<BusinessException>(() => sales.Tables.List());

            using var cook = await accounts.SignInAsync(StaffRole.Cook, "asci", passwords[2]);
            var kitchen = cook.OpenWorkspace(database.Open);
            Assert.Throws<BusinessException>(() => kitchen.Payments.Bill(id));
            Assert.Throws<BusinessException>(() => kitchen.Products.List());
            Assert.Throws<BusinessException>(() => kitchen.Kitchen.List(OrderStatus.Pending));
            Assert.Throws<BusinessException>(() => ((IOrderService)kitchen.Kitchen).Get(id));
            Assert.Contains(kitchen.Kitchen.Tickets(), t => t.Id == id && t.Status == OrderStatus.Pending && t.Items.Count == 2);
            kitchen.Kitchen.Start(id);
            Assert.Throws<BusinessException>(() => kitchen.Kitchen.Start(id));
            kitchen.Kitchen.MarkReady(id);
            Assert.Throws<BusinessException>(() => kitchen.Kitchen.MarkReady(id));
            cook.Dispose();
            Assert.Throws<BusinessException>(() => kitchen.Kitchen.Tickets());

            using var next = await accounts.SignInAsync(StaffRole.Waiter, "garson", passwords[1]);
            var payment = next.OpenWorkspace(database.Open);
            Assert.Equal(OrderStatus.Ready, payment.Orders.Get(id).Status);
            Assert.Equal(total, payment.Payments.Bill(id).Total);
            payment.Payments.Pay(id, PaymentMethod.Card);
            Assert.Throws<BusinessException>(() => payment.Payments.Pay(id, PaymentMethod.Card));
            Assert.Contains(payment.Tables.Available(), t => t.Id == table.Id);

            using var administrator = await accounts.SignInAsync(StaffRole.Administrator, "yonetici", passwords[0]);
            var manager = administrator.OpenWorkspace(database.Open);
            Assert.Equal(SalesSource.SyntheticDemo, manager.Forecasts.ForecastDemo().Source);
            var paid = Assert.Single(manager.Orders.History(), order => order.Id == id);
            Assert.Equal(PaymentMethod.Card, paid.PaymentMethod);
            Assert.Equal(total, paid.Total);
            Assert.Equal(total, manager.Dashboard.Get().Revenue);
            int cancelId = payment.Orders.Send(table.Id, draft);
            payment.Orders.CancelConfirmed(payment.Orders.Get(cancelId));
            Assert.Equal(OrderStatus.Cancelled, manager.Orders.Get(cancelId).Status);
            Assert.Throws<BusinessException>(() => payment.Payments.Pay(cancelId, PaymentMethod.Cash));
        }
        finally { File.Delete(path); }
    }
}
