namespace RestaurantFlowAI.Domain;

public sealed class Category
{
    public int Id { get; private set; }
    public required string Name { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Product> Products { get; } = new List<Product>();
}
