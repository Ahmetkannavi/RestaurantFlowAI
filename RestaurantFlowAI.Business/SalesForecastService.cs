using RestaurantFlowAI.Domain;

namespace RestaurantFlowAI.Business;

public enum SalesSource { PaidOrders, SyntheticDemo }

public sealed record ForecastErrors(double Mae, double Rmse);
public sealed record SalesForecast(DateOnly TargetDay, decimal ExpectedRevenue, SalesSource Source,
    int HistoryDays, int TrainingRows, int EvaluationDays, ForecastErrors Model, ForecastErrors WeeklyBaseline)
{
    public string SourceLabel => Source == SalesSource.SyntheticDemo
        ? "Sentetik gösterim verisi"
        : "Ödenmiş siparişler";
}

public interface ISalesForecastService
{
    SalesForecast ForecastToday();
    SalesForecast ForecastDemo();
}

internal sealed class SalesForecastService(RestaurantStore store, TimeProvider clock) : ISalesForecastService
{
    public SalesForecast ForecastToday()
    {
        var today = RestaurantTime.Day(clock.GetUtcNow().UtcDateTime);
        var start = RestaurantTime.StartUtc(today.AddDays(-365));
        var end = RestaurantTime.StartUtc(today);
        var payments = store.Read(db => db.Orders
            .Where(order => order.Status == OrderStatus.Paid && order.ClosedAt >= start && order.ClosedAt < end)
            .ToList());
        if (payments.Count == 0)
            throw new BusinessException("Tahmin için tamamlanmış günlere ait ödenmiş sipariş geçmişi gerekiyor.");

        var totals = payments.GroupBy(order => RestaurantTime.Day(order.ClosedAt!.Value))
            .ToDictionary(group => group.Key, group => group.Sum(order => order.Total));
        var first = totals.Keys.Min();
        var series = Enumerable.Range(0, today.DayNumber - first.DayNumber)
            .Select(i => first.AddDays(i))
            .Select(day => new DailySales(day, totals.GetValueOrDefault(day))).ToArray();
        return DailySalesModel.Forecast(series, SalesSource.PaidOrders);
    }

    public SalesForecast ForecastDemo() =>
        DailySalesModel.Forecast(DemoSales.Generate(), SalesSource.SyntheticDemo);
}
