namespace RestaurantFlowAI.Domain;

public sealed class Product
{
    public int Id { get; private set; }
    public int CategoryId { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;
    public Category Category { get; private set; } = null!;
}
