using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace RestaurantFlowAI.Tests;

public sealed class IntegrityTests
{
    [Fact]
    public void RenamingMenuAndTableCannotRelabelTickets()
    {
        using var database = new TestDatabase();
        var app = database.Services;
        var id = app.Orders.Open(1, new NewItem(2, 1));
        app.Kitchen.Start(id);
        app.Products.Update(2, 1, "Limonata", 50);
        var ticket = Assert.Single(app.Kitchen.List(OrderStatus.Preparing));
        Assert.Equal("Çay", Assert.Single(ticket.Items).ProductName);
        app.Kitchen.MarkReady(id);
        app.Payments.Pay(id, PaymentMethod.Card);
        app.Tables.Update(1, 5, 2);
        var bill = app.Payments.Bill(id);
        Assert.Equal(1, bill.TableNumber);
        Assert.Equal("Çay", Assert.Single(bill.Items).ProductName);
        Assert.Equal(25m, bill.Total);
        var next = app.Orders.Open(1, new NewItem(2, 1));
        Assert.Equal(5, app.Orders.Get(next).TableNumber);
        Assert.Equal("Limonata", Assert.Single(app.Orders.Get(next).Items).ProductName);
    }

    [Fact]
    public void MaximumOrderAndDailyTotalsKeepTheirCents()
    {
        using var database = new TestDatabase();
        var app = new RestaurantServices(database.Open,
            new TestClock(new DateTimeOffset(2026, 12, 20, 8, 0, 0, TimeSpan.Zero)));
        app.Products.SetPrice(1, Money.MaxAmount);
        app.Products.SetPrice(2, 0.01m);
        Assert.Throws<BusinessException>(() => app.Orders.Open(1, new NewItem(1, int.MaxValue)));
        for (var i = 0; i < 2; i++)
        {
            var id = app.Orders.Open(1, new NewItem(1, 1));
            var line = Assert.Single(app.Orders.Get(id).Items);
            Assert.Throws<BusinessException>(() => app.Orders.Add(id, 2, 1));
            Assert.Throws<BusinessException>(() => app.Orders.ChangeQuantity(id, line.Id, 2));
            Assert.Equal(Money.MaxAmount, app.Payments.Bill(id).Total);
            app.Kitchen.Start(id);
            app.Kitchen.MarkReady(id);
            app.Payments.Pay(id, PaymentMethod.Card);
        }
        Assert.Equal(2m * Money.MaxAmount, app.Dashboard.Get().Revenue);
    }

    [Fact]
    public void NullItemInputsDoNotOpenAnOrder()
    {
        using var database = new TestDatabase();
        var orders = database.Services.Orders;
        Assert.Throws<BusinessException>(() => orders.Open(1, null!));
        Assert.Throws<BusinessException>(() => orders.Open(1, new NewItem(1, 1), null!));
        Assert.Empty(orders.Active());
    }

    [Fact]
    public async Task ConcurrentOpensAllowExactlyOneOrder()
    {
        using var database = new TestDatabase();
        var results = await Compete(() => database.Services.Orders.Open(1, new NewItem(1, 1)));
        Assert.Single(results, result => result is null);
        Assert.Equal("Masada açık sipariş var.", Assert.Single(results, result => result != null));
        Assert.Equal(75m, Assert.Single(database.Services.Orders.Active()).Total);
    }

    [Fact]
    public async Task ConcurrentPaymentsCloseOnlyOnce()
    {
        using var database = new TestDatabase();
        var app = database.Services;
        var id = app.Orders.Open(1, new NewItem(2, 2));
        app.Kitchen.Start(id);
        app.Kitchen.MarkReady(id);
        var results = await Compete(() => app.Payments.Pay(id, PaymentMethod.Card));
        Assert.Single(results, result => result is null);
        Assert.Equal("Yalnızca hazır siparişin ödemesi alınabilir.", Assert.Single(results, result => result != null));
        Assert.Equal(50m, Assert.Single(app.Orders.History()).Total);
    }

    private static async Task<string?[]> Compete(Action action)
    {
        using var start = new Barrier(2);
        string? TryOnce()
        {
            if (!start.SignalAndWait(TimeSpan.FromSeconds(15)))
                throw new TimeoutException("İki işlem aynı anda başlatılamadı.");
            try
            {
                action();
                return null;
            }
            catch (BusinessException error)
            {
                return error.Message;
            }
        }
        return await Task.WhenAll(Task.Run(TryOnce), Task.Run(TryOnce));
    }

    [Fact]
    public void FailureOnSecondLineRollsBackOrderAndFirstLine()
    {
        using var database = new TestDatabase();
        using var db = database.Open();
        db.Database.ExecuteSqlRaw("""
            CREATE TRIGGER TR_Test_SecondLine BEFORE INSERT ON OrderItems
            WHEN (SELECT COUNT(*) FROM OrderItems) = 1
            BEGIN
                SELECT RAISE(ABORT, 'İkinci kalem deneme hatası');
            END;
            """);
        var app = database.Services;
        var error = Assert.Throws<BusinessException>(() =>
            app.Orders.Open(1, new NewItem(1, 2), new NewItem(2, 1)));
        Assert.Contains("İkinci kalem deneme hatası", error.GetBaseException().Message);
        Assert.Empty(db.Orders);
        Assert.Empty(db.OrderItems);
        Assert.Equal(3, app.Tables.Available().Count);
    }

    [Fact]
    public void FirstMigrationUpgradePreservesSalesAndProtectsHistory()
    {
        using var database = new TestDatabase();
        using var db = database.Open();
        var migrator = db.GetService<IMigrator>();
        migrator.Migrate("20261220004555_InitialCreate");
        db.Database.ExecuteSqlRaw("""
            INSERT INTO Orders (Id, RestaurantTableId, CreatedAt, ClosedAt, Status, PaymentMethod)
            VALUES (1, 1, 639020000000000000, 639020000000000001, 3, 0);
            INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPriceCents) VALUES (1, 1, 2, 7500);
            """);
        db.Database.Migrate();
        db.Database.Migrate();
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Empty(db.Database.GetPendingMigrations());
        database.Services.Products.Update(1, 1, "Filtre Kahve", 100);
        database.Services.Tables.Update(1, 9, 6);
        var bill = database.Services.Orders.Get(1);
        Assert.Equal(150m, bill.Total);
        Assert.Equal(1, bill.TableNumber);
        Assert.Equal("Türk Kahvesi", Assert.Single(bill.Items).ProductName);
        Assert.Equal(3, db.Products.Count());
        Assert.Throws<SqliteException>(() => db.Database.ExecuteSqlRaw("DELETE FROM OrderItems"));
        Assert.Throws<SqliteException>(() => db.Database.ExecuteSqlRaw("UPDATE OrderItems SET Quantity = 10"));
        Assert.Throws<SqliteException>(() => db.Database.ExecuteSqlRaw("UPDATE Orders SET PaymentMethod = 1"));
        Assert.Throws<SqliteException>(() => db.Database.ExecuteSqlRaw("DELETE FROM Orders"));
    }

    [Fact]
    public void KitchenCannotSkipStatesAndLineIdsBelongToTheirOrder()
    {
        using var database = new TestDatabase();
        var app = database.Services;
        var first = app.Orders.Open(1, new NewItem(1, 2));
        var second = app.Orders.Open(2, new NewItem(2, 1));
        var line = Assert.Single(app.Orders.Get(first).Items);
        Assert.Throws<BusinessException>(() => app.Orders.Remove(second, line.Id));
        Assert.Throws<BusinessException>(() => app.Orders.ChangeQuantity(second, line.Id, 3));
        Assert.Throws<BusinessException>(() => app.Kitchen.MarkReady(first));
        app.Kitchen.Start(first);
        Assert.Throws<BusinessException>(() => app.Kitchen.Start(first));
        Assert.Throws<BusinessException>(() => app.Orders.Remove(first, line.Id));
        app.Kitchen.MarkReady(first);
        Assert.Throws<BusinessException>(() => app.Kitchen.MarkReady(first));
        Assert.Throws<BusinessException>(() => app.Orders.ChangeQuantity(first, line.Id, 3));
        Assert.Equal(150m, app.Payments.Bill(first).Total);
    }

    [Fact]
    public void DomainRejectsTimeReversalAndKeepsTerminalState()
    {
        using var database = new TestDatabase();
        using var db = database.Open();
        var order = new Order { RestaurantTableId = 1 };
        Assert.Throws<OrderRuleException>(() => order.StartPreparation());
        order.AddItem(db.Products.First(row => row.Id == 2), 1);
        order.StartPreparation();
        order.MarkReady();
        Assert.Throws<OrderRuleException>(() => order.Pay(PaymentMethod.Cash, order.CreatedAt.AddTicks(-1)));
        Assert.Throws<OrderRuleException>(() => order.Pay(PaymentMethod.Card, DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Local)));
        Assert.Null(order.PaymentMethod);
        Assert.Null(order.ClosedAt);
        order.Pay(PaymentMethod.Card, order.CreatedAt);
        Assert.Throws<OrderRuleException>(() => order.Cancel(order.CreatedAt));
        Assert.Throws<OrderRuleException>(() => order.Pay(PaymentMethod.Cash, order.CreatedAt));
        Assert.Equal(PaymentMethod.Card, order.PaymentMethod);
    }
}
