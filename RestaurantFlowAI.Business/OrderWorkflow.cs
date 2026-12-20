using Microsoft.EntityFrameworkCore;
using RestaurantFlowAI.Data;
using RestaurantFlowAI.Domain;

namespace RestaurantFlowAI.Business;

internal sealed class OrderWorkflow(RestaurantStore store, TimeProvider clock)
    : IOrderService, IKitchenService, IPaymentService
{
    public int Open(int tableId, params NewItem[] items)
    {
        var order = new Order { RestaurantTableId = tableId, CreatedAt = clock.GetUtcNow().UtcDateTime };
        store.Write(db =>
        {
            if (!TableService.Find(db, tableId).IsActive)
                throw new BusinessException("Pasif masada sipariş açılamaz.");
            TableService.RequireVacant(db, tableId);
            foreach (var item in items)
                order.Items.Add(CreateLine(db, item.ProductId, item.Quantity));
            db.Orders.Add(order);
        });
        return order.Id;
    }

    public void Add(int orderId, int productId, int quantity) => store.Write(db =>
    {
        var order = Find(db, orderId, OrderStatus.Pending);
        order.Items.Add(CreateLine(db, productId, quantity));
    });

    public void ChangeQuantity(int orderId, int itemId, int quantity) => store.Write(db =>
    {
        var item = FindLine(db, orderId, itemId);
        ValidateQuantity(quantity);
        if (quantity > item.Quantity)
            RequireOrderable(db, item.ProductId);
        item.Quantity = quantity;
    });

    public void Remove(int orderId, int itemId) =>
        store.Write(db => db.OrderItems.Remove(FindLine(db, orderId, itemId)));

    public void Cancel(int orderId) => store.Write(db =>
    {
        var order = Find(db, orderId, OrderStatus.Pending, OrderStatus.Preparing);
        order.Status = OrderStatus.Cancelled;
        order.ClosedAt = ClosingTime(order);
    });

    public void Start(int orderId) => store.Write(db =>
    {
        var order = Find(db, orderId, OrderStatus.Pending);
        EnsureBillable(order);
        order.Status = OrderStatus.Preparing;
    });

    public void MarkReady(int orderId) => store.Write(db =>
    {
        var order = Find(db, orderId, OrderStatus.Preparing);
        EnsureBillable(order);
        order.Status = OrderStatus.Ready;
    });

    public void Pay(int orderId, PaymentMethod method) => store.Write(db =>
    {
        var order = Find(db, orderId, OrderStatus.Ready);
        EnsureBillable(order);
        if (!Enum.IsDefined(method))
            throw new BusinessException("Nakit veya kart seçin.");
        order.Status = OrderStatus.Paid;
        order.PaymentMethod = method;
        order.ClosedAt = ClosingTime(order);
    });

    public OrderDto Bill(int orderId) => Get(orderId);

    public OrderDto Get(int orderId) => store.Read(db =>
        Describe(WithDetails(db.Orders).SingleOrDefault(order => order.Id == orderId)
            ?? throw new BusinessException("Sipariş bulunamadı.")));

    public OrderDto? ActiveForTable(int tableId) => store.Read(db =>
    {
        var order = WithDetails(db.ActiveOrders).SingleOrDefault(row => row.RestaurantTableId == tableId);
        return order is null ? null : Describe(order);
    });

    public IReadOnlyList<OrderDto> Active() => store.Read(db =>
        WithDetails(db.ActiveOrders).OrderBy(order => order.CreatedAt).ThenBy(order => order.Id)
            .AsEnumerable().Select(Describe).ToList());

    public IReadOnlyList<OrderDto> History() => store.Read(db =>
        WithDetails(db.Orders).Where(order => order.ClosedAt != null)
            .OrderByDescending(order => order.ClosedAt).ThenByDescending(order => order.Id)
            .AsEnumerable().Select(Describe).ToList());

    public IReadOnlyList<OrderDto> List(OrderStatus status)
    {
        if (status is not (OrderStatus.Pending or OrderStatus.Preparing or OrderStatus.Ready))
            throw new BusinessException("Mutfak için bekleyen, hazırlanan veya hazır siparişleri seçin.");
        return store.Read(db => WithDetails(db.Orders).Where(order => order.Status == status)
            .OrderBy(order => order.CreatedAt).ThenBy(order => order.Id)
            .AsEnumerable().Select(Describe).ToList());
    }

    internal static IQueryable<Order> WithDetails(IQueryable<Order> orders) =>
        orders.Include(order => order.RestaurantTable).Include(order => order.Items).ThenInclude(item => item.Product);

    internal static OrderDto Describe(Order order) => new(order.Id, order.RestaurantTableId,
        order.RestaurantTable.TableNumber, order.CreatedAt, order.ClosedAt, order.Status, order.PaymentMethod,
        order.Items.OrderBy(item => item.Id)
            .Select(item => new OrderLineDto(item.Id, item.ProductId, item.Product.Name, item.Quantity, item.UnitPrice))
            .ToArray());

    private DateTime ClosingTime(Order order)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        if (now < order.CreatedAt)
            throw new BusinessException("Kapanış saati açılıştan önce. Sistem saatini kontrol edin.");
        return now;
    }

    private static Order Find(RestaurantDbContext db, int orderId, params OrderStatus[] allowed)
    {
        var order = db.Orders.SingleOrDefault(row => row.Id == orderId)
            ?? throw new BusinessException("Sipariş bulunamadı.");
        if (!allowed.Contains(order.Status))
            throw new BusinessException("Siparişin mevcut durumu bu işleme izin vermiyor.");
        return order;
    }

    private static OrderItem FindLine(RestaurantDbContext db, int orderId, int itemId) =>
        Find(db, orderId, OrderStatus.Pending).Items.SingleOrDefault(item => item.Id == itemId)
            ?? throw new BusinessException("Sipariş kalemi bulunamadı.");

    private static OrderItem CreateLine(RestaurantDbContext db, int productId, int quantity)
    {
        ValidateQuantity(quantity);
        return new OrderItem(RequireOrderable(db, productId), quantity);
    }

    private static Product RequireOrderable(RestaurantDbContext db, int productId)
    {
        var product = db.Products.Include(row => row.Category).SingleOrDefault(row => row.Id == productId)
            ?? throw new BusinessException("Ürün bulunamadı.");
        if (!product.IsActive || !product.Category.IsActive || product.Price <= 0)
            throw new BusinessException("Ürün ve kategorisi etkin, fiyatı pozitif olmalıdır.");
        return product;
    }

    private static void ValidateQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new BusinessException("Ürün adedi sıfırdan büyük olmalıdır.");
    }

    private static void EnsureBillable(Order order)
    {
        if (order.Items.Count == 0 || order.Items.Any(item => item.UnitPrice <= 0))
            throw new BusinessException("Sipariş, geçerli fiyatlı ürün içermelidir.");
    }
}
