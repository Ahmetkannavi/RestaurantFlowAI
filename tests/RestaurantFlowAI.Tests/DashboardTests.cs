namespace RestaurantFlowAI.Tests;

internal sealed class TestClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}

public sealed class DashboardTests
{
    [Fact]
    public void LocalMidnightUsesPaymentTimeAndIncludesOnlyPaidSales()
    {
        using var database = new TestDatabase();
        var clock = new TestClock(new DateTimeOffset(2026, 12, 12, 21, 0, 0, TimeSpan.Zero));
        var app = new RestaurantServices(database.Open, clock);

        int Ready(int productId, int quantity)
        {
            var id = app.Orders.Open(1, new NewItem(productId, quantity));
            app.Kitchen.Start(id);
            app.Kitchen.MarkReady(id);
            return id;
        }

        app.Payments.Pay(Ready(1, 1), PaymentMethod.Card);
        clock.Now = clock.Now.AddDays(1);
        app.Payments.Pay(Ready(2, 2), PaymentMethod.Cash);
        clock.Now = clock.Now.AddDays(6).AddTicks(-1);
        app.Payments.Pay(Ready(3, 1), PaymentMethod.Cash);
        var overnight = Ready(2, 3);
        clock.Now = clock.Now.AddTicks(1);
        app.Payments.Pay(overnight, PaymentMethod.Card);
        var bill = app.Payments.Bill(overnight);
        Assert.Equal(new DateTime(2026, 12, 20), bill.ClosedAtLocal);
        Assert.Equal(new DateTime(2026, 12, 20).AddTicks(-1), bill.CreatedAtLocal);
        app.Products.SetPrice(1, 10.01m);
        app.Payments.Pay(Ready(1, 1), PaymentMethod.Cash);
        app.Orders.Cancel(app.Orders.Open(1, new NewItem(3, 15)));
        var activeId = app.Orders.Open(1, new NewItem(3, 20));
        app.Tables.SetActive(2, false);

        var dashboard = app.Dashboard.Get();
        Assert.Equal(new DateOnly(2026, 12, 20), dashboard.Today);
        Assert.Equal(85.01m, dashboard.Revenue);
        Assert.Equal(2, dashboard.PaidCount);
        Assert.Equal(42.51m, dashboard.AverageBill);
        Assert.Equal(1, dashboard.ActiveCount);
        Assert.Equal(1, dashboard.AvailableTables);
        Assert.Equal(1, dashboard.OccupiedTables);
        Assert.Equal("Çay", dashboard.BestSellers[0].Name);
        Assert.Equal(3, dashboard.BestSellers[0].Quantity);
        Assert.Equal(activeId, dashboard.RecentOrders[0].Id);
        Assert.Equal(5, dashboard.RecentOrders.Count);
        Assert.Equal(new decimal[] { 50, 0, 0, 0, 0, 95, 85.01m },
            dashboard.LastSevenDays.Select(day => day.Revenue));
    }

    [Fact]
    public void EmptyDatabaseProducesZeroStatistics()
    {
        using var database = new TestDatabase();
        var app = database.Services;
        foreach (var table in app.Tables.List())
            app.Tables.Delete(table.Id);
        foreach (var product in app.Products.List())
            app.Products.Delete(product.Id);
        foreach (var category in app.Categories.List())
            app.Categories.Delete(category.Id);

        var dashboard = app.Dashboard.Get();
        Assert.Empty(dashboard.RecentOrders);
        Assert.Empty(dashboard.BestSellers);
        Assert.Equal(0, dashboard.PaidCount);
        Assert.Equal(0m, dashboard.Revenue);
        Assert.Equal(0m, dashboard.AverageBill);
        Assert.Equal(0, dashboard.OccupiedTables);
        Assert.Equal(0, dashboard.AvailableTables);
        Assert.Equal(7, dashboard.LastSevenDays.Count);
        Assert.All(dashboard.LastSevenDays, day => Assert.Equal(0m, day.Revenue));
    }
}
