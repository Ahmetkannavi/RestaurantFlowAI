using Xunit.Abstractions;

namespace RestaurantFlowAI.Tests;

public sealed class ForecastTests(ITestOutputHelper output)
{
    [Fact]
    public void DemoTrainsPredictsAndLeavesDatabaseUntouched()
    {
        using var database = new TestDatabase();
        var app = database.Services;
        var result = app.Forecasts.ForecastDemo();
        output.WriteLine(System.Text.Json.JsonSerializer.Serialize(result));
        Assert.Equal(SalesSource.SyntheticDemo, result.Source);
        Assert.Contains("Sentetik", result.SourceLabel);
        Assert.Equal(new DateOnly(2026, 4, 27), result.TargetDay);
        Assert.Equal(112, result.HistoryDays);
        Assert.Equal(91, result.EvaluationTrainingRows);
        Assert.Equal(105, result.FinalTrainingRows);
        Assert.Equal(14, result.EvaluationDays);
        Assert.InRange(result.ExpectedRevenue, 1000m, 12000m);
        Assert.InRange(result.Model.Mae, 0.01, 4000);
        Assert.InRange(result.Model.Rmse, result.Model.Mae, 5000);
        var history = DemoSales.Generate();
        var differences = Enumerable.Range(98, 14)
            .Select(i => (double)(history[i].Revenue - history[i - 7].Revenue)).ToArray();
        Assert.Equal(differences.Average(Math.Abs), result.WeeklyBaseline.Mae, 6);
        Assert.Equal(Math.Sqrt(differences.Average(value => value * value)), result.WeeklyBaseline.Rmse, 6);
        Assert.Equal(result, app.Forecasts.ForecastDemo());
        Assert.Empty(app.Dashboard.Get().RecentOrders);
        Assert.Empty(app.Orders.History());
        Assert.Throws<BusinessException>(() => app.Forecasts.ForecastToday());
    }

    [Fact]
    public void PaidHistoryExcludesTodayAndCancelledOrders()
    {
        using var database = new TestDatabase();
        var clock = new TestClock(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var app = new RestaurantServices(database.Open, clock);
        void Pay(int quantity)
        {
            var id = app.Orders.Open(1, new NewItem(2, quantity));
            app.Kitchen.Start(id);
            app.Kitchen.MarkReady(id);
            app.Payments.Pay(id, PaymentMethod.Cash);
        }

        for (var day = 0; day < 56; day++)
        {
            if (day != 20)
                Pay(day % 7 + 1);
            if (day == 54)
                Assert.Throws<BusinessException>(() => app.Forecasts.ForecastToday());
            clock.Now = clock.Now.AddDays(1);
        }
        var before = app.Forecasts.ForecastToday();
        Assert.Equal(SalesSource.PaidOrders, before.Source);
        Assert.Equal(56, before.HistoryDays);
        Assert.Equal(new DateOnly(2026, 2, 26), before.TargetDay);
        Assert.InRange(before.ExpectedRevenue, 0.01m, 500m);
        Assert.Equal(0, before.WeeklyBaseline.Mae);
        Pay(800);
        Assert.Equal(before, app.Forecasts.ForecastToday());
        clock.Now = clock.Now.AddDays(-1);
        app.Orders.Cancel(app.Orders.Open(1, new NewItem(1, 300)));
        Assert.Equal(before, new RestaurantServices(database.Open, new TestClock(clock.Now.AddDays(1)))
            .Forecasts.ForecastToday());
    }

    [Fact]
    public void InvalidSeriesAndInsufficientTrainingAreRejected()
    {
        var days = DemoSales.Generate().ToArray();
        void Reject(DailySales[] data) =>
            Assert.Throws<BusinessException>(() => DailySalesModel.Forecast(data, SalesSource.SyntheticDemo));

        Reject(days[..55]);
        Reject(days.Select(day => day with { Revenue = 0 }).ToArray());
        Reject(days.Where((_, i) => i != 40).ToArray());
        days[0] = days[0] with { Revenue = -1 };
        Reject(days);
    }
}
