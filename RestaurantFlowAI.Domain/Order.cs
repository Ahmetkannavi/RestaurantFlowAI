namespace RestaurantFlowAI.Domain;

public sealed class Order
{
    public int Id { get; private set; }
    public int RestaurantTableId { get; init; }
    public int? TableNumberAtOpening { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; private set; }
    public OrderStatus Status { get; private set; } = OrderStatus.Pending;
    public PaymentMethod? PaymentMethod { get; private set; }
    public RestaurantTable RestaurantTable { get; private set; } = null!;
    private readonly List<OrderItem> _items = [];
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    // Veri katmanı siparişle birlikte tüm kalemleri yükler.
    public decimal Total => Money.Sum(_items.Select(item => item.UnitPrice * item.Quantity));

    public void AddItem(Product product, int quantity)
    {
        RequirePending();
        if (quantity <= 0)
            throw new OrderRuleException("Ürün adedi sıfırdan büyük olmalıdır.");
        var item = new OrderItem(product, quantity);
        ValidateAmount(Total + item.UnitPrice * quantity);
        _items.Add(item);
    }

    public OrderItem EditableItem(int itemId)
    {
        RequirePending();
        return _items.SingleOrDefault(item => item.Id == itemId)
            ?? throw new OrderRuleException("Sipariş kalemi bulunamadı.");
    }

    public void ChangeQuantity(int itemId, int quantity)
    {
        var item = EditableItem(itemId);
        if (quantity <= 0)
            throw new OrderRuleException("Ürün adedi sıfırdan büyük olmalıdır.");
        ValidateAmount(Total + item.UnitPrice * (quantity - item.Quantity));
        item.Quantity = quantity;
    }

    public void StartPreparation()
    {
        RequirePending();
        RequireBillable();
        Status = OrderStatus.Preparing;
    }

    public void MarkReady()
    {
        if (Status != OrderStatus.Preparing)
            throw new OrderRuleException("Yalnızca hazırlanan sipariş hazır olarak işaretlenebilir.");
        RequireBillable();
        Status = OrderStatus.Ready;
    }

    public void Pay(PaymentMethod method, DateTime utc)
    {
        if (Status != OrderStatus.Ready)
            throw new OrderRuleException("Yalnızca hazır siparişin ödemesi alınabilir.");
        if (!Enum.IsDefined(method))
            throw new OrderRuleException("Nakit veya kart seçin.");
        RequireBillable();
        Close(OrderStatus.Paid, utc);
        PaymentMethod = method;
    }

    public void Cancel(DateTime utc)
    {
        if (Status is not (OrderStatus.Pending or OrderStatus.Preparing))
            throw new OrderRuleException("Yalnızca bekleyen veya hazırlanan sipariş iptal edilebilir.");
        Close(OrderStatus.Cancelled, utc);
    }

    private void Close(OrderStatus status, DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc || utc < CreatedAt)
            throw new OrderRuleException("Kapanış saati geçersiz. Sistem saatini kontrol edin.");
        Status = status;
        ClosedAt = utc;
    }

    private void RequireBillable()
    {
        if (_items.Count == 0 || _items.Any(item => item.UnitPrice <= 0))
            throw new OrderRuleException("Sipariş, geçerli fiyatlı ürün içermelidir.");
        ValidateAmount(Total);
    }

    private static void ValidateAmount(decimal total)
    {
        if (total > Money.MaxAmount)
            throw new OrderRuleException("Sipariş toplamı izin verilen kuruş sınırını aşıyor.");
    }

    private void RequirePending()
    {
        if (Status != OrderStatus.Pending)
            throw new OrderRuleException("Bu işlem yalnızca bekleyen siparişlerde yapılabilir.");
    }
}

public sealed class OrderRuleException(string message) : InvalidOperationException(message);
