namespace RestaurantFlowAI.Domain;

public sealed class Order
{
    public int Id { get; private set; }
    public int RestaurantTableId { get; init; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public PaymentMethod? PaymentMethod { get; set; }
    public RestaurantTable RestaurantTable { get; private set; } = null!;
    public ICollection<OrderItem> Items { get; } = new List<OrderItem>();

    // Kayıtlı bir siparişin toplamını hesaplamadan önce tüm kalemlerini yükleyin.
    public decimal Total => Items.Sum(item => item.UnitPrice * item.Quantity);
}
