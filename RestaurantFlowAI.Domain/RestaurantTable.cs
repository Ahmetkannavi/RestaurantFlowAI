namespace RestaurantFlowAI.Domain;

public sealed class RestaurantTable
{
    public int Id { get; private set; }
    public int TableNumber { get; set; }
    public int Capacity { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Order> Orders { get; } = new List<Order>();
}
