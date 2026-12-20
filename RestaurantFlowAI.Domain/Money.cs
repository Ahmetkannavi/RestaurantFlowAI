namespace RestaurantFlowAI.Domain;

public static class Money
{
    public const decimal MaxAmount = long.MaxValue / 100m;

    // Tam kuruşları toplayarak decimal taşmasında sessiz yuvarlamayı önler.
    public static decimal Sum(IEnumerable<decimal> amounts)
    {
        try
        {
            return amounts.Sum(amount => amount * 100m) / 100m;
        }
        catch (OverflowException)
        {
            throw new OrderRuleException("Parasal toplam kuruş hassasiyetinde hesaplanamıyor.");
        }
    }
}
