using Microsoft.EntityFrameworkCore;
using RestaurantFlowAI.Domain;

namespace RestaurantFlowAI.Business;

public sealed record DailySales(DateOnly Day, decimal Revenue);
public sealed record BestSeller(int ProductId, string Name, long Quantity);
public sealed record DashboardDto(DateOnly Today, decimal Revenue, int PaidCount, decimal AverageBill,
    int ActiveCount, int AvailableTables, int OccupiedTables, IReadOnlyList<BestSeller> BestSellers,
    IReadOnlyList<OrderDto> RecentOrders, IReadOnlyList<DailySales> LastSevenDays);

public interface IDashboardService
{
    DashboardDto Get();
}

public static class RestaurantTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");

    public static DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Zone);

    internal static DateOnly Day(DateTime utc) => DateOnly.FromDateTime(Local(utc));

    internal static DateTime StartUtc(DateOnly day) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), Zone);
}

internal sealed class DashboardService(RestaurantStore store, TimeProvider clock) : IDashboardService
{
    public DashboardDto Get() => store.Read(db =>
    {
        using var snapshot = db.Database.BeginTransaction();
        var today = RestaurantTime.Day(clock.GetUtcNow().UtcDateTime);
        var first = today.AddDays(-6);
        var start = RestaurantTime.StartUtc(first);
        var end = RestaurantTime.StartUtc(today.AddDays(1));

        var paid = db.Orders.Where(order => order.Status == OrderStatus.Paid
                && order.ClosedAt >= start && order.ClosedAt < end)
            .Include(order => order.Items).ThenInclude(item => item.Product).ToList();
        var activeCount = db.ActiveOrders.Count();
        var available = db.RestaurantTables.Count(table => table.IsActive &&
            !db.ActiveOrders.Any(order => order.RestaurantTableId == table.Id));
        var recent = OrderWorkflow.WithDetails(db.Orders)
            .OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.Id)
            .Take(5).ToList().Select(OrderWorkflow.Describe).ToList();
        snapshot.Commit();

        var byDay = paid.ToLookup(order => RestaurantTime.Day(order.ClosedAt!.Value));
        var daily = Enumerable.Range(0, 7).Select(index => first.AddDays(index))
            .Select(day => new DailySales(day, Money.Sum(byDay[day].Select(order => order.Total)))).ToList();
        var todayPaid = byDay[today].ToList();
        var best = todayPaid.SelectMany(order => order.Items)
            .GroupBy(item => new { item.ProductId, Name = item.ProductNameAtOrder ?? item.Product.Name })
            .Select(group => new BestSeller(group.Key.ProductId, group.Key.Name, group.Sum(item => (long)item.Quantity)))
            .OrderByDescending(product => product.Quantity).ThenBy(product => product.ProductId)
            .ThenBy(product => product.Name, StringComparer.Ordinal)
            .Take(5).ToList();

        var revenue = daily[^1].Revenue;
        var average = todayPaid.Count == 0 ? 0m :
            decimal.Round(revenue / todayPaid.Count, 2, MidpointRounding.AwayFromZero);
        // Filtreli benzersiz indeks açık sipariş başına tek masa sağlar.
        return new DashboardDto(today, revenue, todayPaid.Count, average, activeCount, available,
            activeCount, best, recent, daily);
    });
}
