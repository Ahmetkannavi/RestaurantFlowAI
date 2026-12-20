namespace RestaurantFlowAI.Tests;

public sealed class WorkflowTests
{
    [Theory]
    [InlineData(PaymentMethod.Card)]
    [InlineData(PaymentMethod.Cash)]
    public void PaymentPreservesHistoryAndReleasesTable(PaymentMethod method)
    {
        using var database = new TestDatabase();
        var app = database.Services;
        app.Products.SetPrice(1, 0.10m);
        app.Products.SetPrice(2, 0.29m);
        var id = app.Orders.Open(1, new NewItem(1, 3));
        app.Products.SetPrice(1, 9m);
        app.Orders.Add(id, 2, 2);
        Assert.Equal(id, Assert.Single(app.Tables.Occupied()).ActiveOrderId);
        Assert.Equal(id, app.Orders.ActiveForTable(1)!.Id);
        Assert.Throws<BusinessException>(() => app.Tables.Delete(1));
        Assert.Throws<BusinessException>(() => app.Tables.SetActive(1, false));
        Assert.Throws<BusinessException>(() => app.Orders.Open(1));
        Assert.Throws<BusinessException>(() => app.Products.Delete(1));
        Assert.Throws<BusinessException>(() => app.Payments.Pay(id, method));
        var pending = Assert.Single(app.Kitchen.List(OrderStatus.Pending));
        Assert.Equal(2, pending.Items.Count);
        Assert.Equal("Bekliyor", pending.StatusLabel);
        Assert.Equal(0.88m, pending.Total);
        app.Kitchen.Start(id);
        Assert.Equal(id, Assert.Single(app.Kitchen.List(OrderStatus.Preparing)).Id);
        Assert.Throws<BusinessException>(() => app.Orders.Add(id, 3, 1));
        Assert.Throws<BusinessException>(() => app.Payments.Pay(id, method));
        app.Kitchen.MarkReady(id);
        Assert.Equal(id, Assert.Single(app.Kitchen.List(OrderStatus.Ready)).Id);
        Assert.Equal(0.88m, app.Payments.Bill(id).Total);
        Assert.Throws<BusinessException>(() => app.Orders.Cancel(id));
        Assert.Throws<BusinessException>(() => app.Payments.Pay(id, (PaymentMethod)12));
        app.Payments.Pay(id, method);
        Assert.Throws<BusinessException>(() => app.Payments.Pay(id, method));
        Assert.Throws<BusinessException>(() => app.Orders.Cancel(id));
        Assert.Throws<BusinessException>(() => app.Orders.Remove(id, pending.Items[0].Id));
        Assert.Throws<BusinessException>(() => app.Orders.ChangeQuantity(id, pending.Items[0].Id, 4));
        Assert.Throws<BusinessException>(() => app.Tables.Delete(1));
        Assert.Empty(app.Orders.Active());
        Assert.Null(app.Orders.ActiveForTable(1));
        Assert.Contains(app.Tables.Available(), table => table.Id == 1);
        var reopened = new RestaurantServices(database.Open);
        reopened.InitializeDatabase();
        var paid = Assert.Single(reopened.Orders.History());
        Assert.Equal(OrderStatus.Paid, paid.Status);
        Assert.Equal(method, paid.PaymentMethod);
        Assert.Equal(method == PaymentMethod.Card ? "Kart" : "Nakit", paid.PaymentLabel);
        Assert.Equal("Ödendi", paid.StatusLabel);
        Assert.Equal("Müsait", reopened.Tables.List()[0].StatusLabel);
        Assert.Equal(0.88m, paid.Total);
        Assert.Equal(DateTimeKind.Utc, paid.ClosedAtUtc!.Value.Kind);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CancellationIsTerminalAndTableCanReopen(bool preparing)
    {
        using var database = new TestDatabase();
        var app = database.Services;
        var id = app.Orders.Open(1, new NewItem(1, 1));
        if (preparing)
            app.Kitchen.Start(id);
        app.Orders.Cancel(id);
        Assert.Throws<BusinessException>(() => app.Payments.Pay(id, PaymentMethod.Cash));
        Assert.Throws<BusinessException>(() => app.Kitchen.Start(id));
        Assert.Throws<BusinessException>(() => app.Orders.Cancel(id));
        Assert.Null(app.Orders.Get(id).PaymentMethod);
        Assert.Equal(3, app.Tables.Available().Count);
        Assert.NotEqual(id, app.Orders.Open(1));
    }

    [Fact]
    public void EditsAreRestrictedToPendingAndValidProducts()
    {
        using var database = new TestDatabase();
        var app = database.Services;
        app.Tables.SetActive(2, false);
        Assert.Throws<BusinessException>(() => app.Orders.Open(2));
        var id = app.Orders.Open(1);
        Assert.Throws<BusinessException>(() => app.Kitchen.Start(id));
        Assert.Throws<BusinessException>(() => app.Kitchen.MarkReady(id));
        Assert.Throws<BusinessException>(() => app.Orders.Add(id, 1, -1));
        app.Orders.Add(id, 1, 1);
        var line = Assert.Single(app.Orders.Get(id).Items);
        Assert.Throws<BusinessException>(() => app.Orders.ChangeQuantity(id, line.Id, 0));
        app.Orders.ChangeQuantity(id, line.Id, 3);
        Assert.Equal(225m, app.Orders.Get(id).Total);
        app.Products.SetActive(1, false);
        Assert.Throws<BusinessException>(() => app.Orders.Add(id, 1, 2));
        Assert.Throws<BusinessException>(() => app.Orders.ChangeQuantity(id, line.Id, 4));
        app.Orders.ChangeQuantity(id, line.Id, 1);
        app.Orders.Remove(id, line.Id);
        Assert.Empty(app.Orders.Get(id).Items);
        app.Categories.SetActive(1, false);
        Assert.Throws<BusinessException>(() => app.Orders.Add(id, 2, 1));
    }
}
