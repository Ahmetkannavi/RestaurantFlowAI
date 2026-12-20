namespace RestaurantFlowAI.Domain;

public sealed class OrderItem
{
    private OrderItem()
    {
    }

    public OrderItem(Product product, int quantity)
    {
        if (product is null)
        {
            throw new ArgumentNullException(nameof(product), "Sipariş kalemi için bir ürün seçilmelidir.");
        }

        if (product.Id <= 0)
        {
            throw new ArgumentException("Siparişe yalnızca kayıtlı ürünler eklenebilir.", nameof(product));
        }

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Adet sıfırdan büyük olmalıdır.");
        }

        ProductId = product.Id;
        ProductNameAtOrder = product.Name;
        Quantity = quantity;
        UnitPrice = product.Price;
    }

    public int Id { get; private set; }
    public int OrderId { get; private set; }
    public int ProductId { get; private set; }
    public string? ProductNameAtOrder { get; private set; }
    public int Quantity { get; internal set; }
    public decimal UnitPrice { get; private set; }
    public Order Order { get; private set; } = null!;
    public Product Product { get; private set; } = null!;
}
