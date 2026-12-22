using RestaurantFlowAI.Domain;

namespace RestaurantFlowAI.Business;

public sealed record NewItem(int ProductId, int Quantity);
public sealed record KitchenLine(string ProductName, int Quantity);
public sealed record KitchenTicket(int Id, int TableNumber, DateTime CreatedAtLocal, OrderStatus Status,
    IReadOnlyList<KitchenLine> Items);

public sealed record OrderLineDto(int Id, int ProductId, string ProductName, int Quantity, decimal UnitPrice)
{
    public decimal Subtotal => UnitPrice * Quantity;
}

public sealed record OrderDto(int Id, int TableId, int TableNumber, DateTime CreatedAtUtc,
    DateTime? ClosedAtUtc, OrderStatus Status, PaymentMethod? PaymentMethod, IReadOnlyList<OrderLineDto> Items)
{
    public decimal Total => Money.Sum(Items.Select(line => line.Subtotal));
    public DateTime CreatedAtLocal => RestaurantTime.Local(CreatedAtUtc);
    public DateTime? ClosedAtLocal => ClosedAtUtc is DateTime utc ? RestaurantTime.Local(utc) : null;
    public string PaymentLabel => PaymentMethod switch
    {
        Domain.PaymentMethod.Cash => "Nakit",
        Domain.PaymentMethod.Card => "Kart",
        _ => "Ödeme yok"
    };

    public string StatusLabel => Status switch
    {
        OrderStatus.Pending => "Bekliyor",
        OrderStatus.Preparing => "Hazırlanıyor",
        OrderStatus.Ready => "Hazır",
        OrderStatus.Paid => "Ödendi",
        OrderStatus.Cancelled => "İptal edildi",
        _ => "Bilinmiyor"
    };
}

public interface IOrderService
{
    int Open(int tableId, params NewItem[] items);
    int Send(int tableId, IReadOnlyList<OrderLineDto> confirmed);
    void Add(int orderId, int productId, int quantity);
    void ChangeQuantity(int orderId, int itemId, int quantity);
    void Remove(int orderId, int itemId);
    void Cancel(int orderId);
    void CancelConfirmed(OrderDto confirmed);
    OrderDto Get(int orderId);
    OrderDto? ActiveForTable(int tableId);
    IReadOnlyList<OrderDto> Active();
    IReadOnlyList<OrderDto> History();
}

public interface IKitchenService
{
    IReadOnlyList<OrderDto> List(OrderStatus status);
    IReadOnlyList<KitchenTicket> Tickets();
    void Start(int orderId);
    void MarkReady(int orderId);
}

public interface IPaymentService
{
    OrderDto Bill(int orderId);
    void Pay(int orderId, PaymentMethod method);
}
