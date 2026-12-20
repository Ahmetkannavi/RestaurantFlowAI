namespace RestaurantFlowAI.Business;

public static class DemoSales
{
    public static IReadOnlyList<DailySales> Generate()
    {
        var first = new DateOnly(2026, 1, 5);
        var random = new Random(42);
        var days = new List<DailySales>();
        for (var i = 0; i < 112; i++)
        {
            var day = first.AddDays(i);
            var weekend = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var revenue = 4500m + 12m * i + (weekend ? 1800m : 0m) + random.Next(-350, 351);
            days.Add(new DailySales(day, revenue));
        }
        return days;
    }
}
