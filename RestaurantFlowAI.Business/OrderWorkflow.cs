using Microsoft.EntityFrameworkCore;
using RestaurantFlowAI.Data;
using RestaurantFlowAI.Domain;

namespace RestaurantFlowAI.Business;

internal sealed class OrderWorkflow(RestaurantStore store, TimeProvider clock, Action sales, Action kitchen, Action admin)
    : IOrderService, IKitchenService, IPaymentService
{
    public int Open(int tableId, params NewItem[] items) => OpenCore(tableId, items);

    public int Send(int tableId, IReadOnlyList<OrderLineDto> confirmed)
    {
        sales();
        var lines = confirmed.ToArray();
        if (lines.Length == 0) throw new BusinessException("Mutfağa göndermeden önce ürün ekleyin.");
        return OpenCore(tableId, lines.Select(line => new NewItem(line.ProductId, line.Quantity)).ToArray(), lines);
    }

    private int OpenCore(int tableId, NewItem[] items, OrderLineDto[]? confirmed = null)
    {
        sales();
        if (items is null || items.Any(item => item is null))
            throw new BusinessException("Geçerli sipariş kalemleri girin.");
        Order order = null!;
        store.Write(db =>
        {
            var table = TableService.Find(db, tableId);
            if (!table.IsActive)
                throw new BusinessException("Pasif masada sipariş açılamaz.");
            TableService.RequireVacant(db, tableId);
            order = new Order
            {
                RestaurantTableId = tableId,
                TableNumberAtOpening = table.TableNumber,
                CreatedAt = clock.GetUtcNow().UtcDateTime
            };
            for (int index = 0; index < items.Length; index++)
            {
                var item = items[index];
                var product = RequireOrderable(db, item.ProductId);
                if (confirmed is not null && (confirmed[index].UnitPrice != product.Price ||
                    confirmed[index].ProductName != product.Name))
                    throw new BusinessException("Menü değişti. Ürünleri yenileyip taslağı kontrol edin.");
                order.AddItem(product, item.Quantity);
            }
            db.Orders.Add(order);
        });
        return order.Id;
    }

    public void Add(int orderId, int productId, int quantity) => Write(sales, db =>
        Find(db, orderId).AddItem(RequireOrderable(db, productId), quantity));

    public void ChangeQuantity(int orderId, int itemId, int quantity) => Write(sales, db =>
    {
        var order = Find(db, orderId);
        var item = order.EditableItem(itemId);
        if (quantity > item.Quantity)
            RequireOrderable(db, item.ProductId);
        order.ChangeQuantity(itemId, quantity);
    });

    public void Remove(int orderId, int itemId) =>
        Write(sales, db => db.OrderItems.Remove(Find(db, orderId).EditableItem(itemId)));

    public void Cancel(int orderId) =>
        Write(sales, db => Find(db, orderId).Cancel(clock.GetUtcNow().UtcDateTime));

    public void CancelConfirmed(OrderDto confirmed) => Write(sales, db =>
    {
        var order = WithDetails(db.Orders).SingleOrDefault(row => row.Id == confirmed.Id)
            ?? throw new BusinessException("Sipariş bulunamadı.");
        var current = Describe(order);
        if (current.TableId != confirmed.TableId || current.Status != confirmed.Status
            || !current.Items.SequenceEqual(confirmed.Items))
            throw new BusinessException("Sipariş değişti. İptal etmeden önce güncel hesabı inceleyin.");

        order.Cancel(clock.GetUtcNow().UtcDateTime);
    });

    public void Start(int orderId) => Write(kitchen, db => Find(db, orderId).StartPreparation());

    public void MarkReady(int orderId) => Write(kitchen, db => Find(db, orderId).MarkReady());

    public void Pay(int orderId, PaymentMethod method) =>
        Write(sales, db => Find(db, orderId).Pay(method, clock.GetUtcNow().UtcDateTime));

    public OrderDto Bill(int orderId) => Get(orderId);

    public OrderDto Get(int orderId) => Read(sales, db =>
        Describe(WithDetails(db.Orders).SingleOrDefault(order => order.Id == orderId)
            ?? throw new BusinessException("Sipariş bulunamadı.")));

    public OrderDto? ActiveForTable(int tableId) => Read(sales, db =>
    {
        var order = WithDetails(db.ActiveOrders).SingleOrDefault(row => row.RestaurantTableId == tableId);
        return order is null ? null : Describe(order);
    });

    public IReadOnlyList<OrderDto> Active() => Read(sales, db =>
        WithDetails(db.ActiveOrders).OrderBy(order => order.CreatedAt).ThenBy(order => order.Id)
            .AsEnumerable().Select(Describe).ToList());

    public IReadOnlyList<OrderDto> History() => Read(admin, db =>
        WithDetails(db.Orders).Where(order => order.ClosedAt != null)
            .OrderByDescending(order => order.ClosedAt).ThenByDescending(order => order.Id)
            .AsEnumerable().Select(Describe).ToList());

    private void Write(Action require, Action<RestaurantDbContext> action)
    {
        require();
        store.Write(action);
    }

    private T Read<T>(Action require, Func<RestaurantDbContext, T> query)
    {
        require();
        return store.Read(query);
    }

    public IReadOnlyList<OrderDto> List(OrderStatus status)
    {
        admin();
        return ReadKitchen(status);
    }

    public IReadOnlyList<KitchenTicket> Tickets()
    {
        kitchen();
        return store.Read(db => WithDetails(db.ActiveOrders).OrderBy(order => order.CreatedAt).ThenBy(order => order.Id)
            .AsEnumerable().Select(order => new KitchenTicket(order.Id,
                order.TableNumberAtOpening ?? order.RestaurantTable.TableNumber, RestaurantTime.Local(order.CreatedAt), order.Status,
                order.Items.OrderBy(item => item.Id).Select(item => new KitchenLine(
                    item.ProductNameAtOrder ?? item.Product.Name, item.Quantity)).ToArray())).ToArray());
    }

    private IReadOnlyList<OrderDto> ReadKitchen(OrderStatus status)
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
        order.TableNumberAtOpening ?? order.RestaurantTable.TableNumber, order.CreatedAt, order.ClosedAt,
        order.Status, order.PaymentMethod,
        order.Items.OrderBy(item => item.Id)
            .Select(item => new OrderLineDto(item.Id, item.ProductId, item.ProductNameAtOrder ?? item.Product.Name,
                item.Quantity, item.UnitPrice))
            .ToArray());

    private static Order Find(RestaurantDbContext db, int orderId) =>
        db.Orders.SingleOrDefault(row => row.Id == orderId)
            ?? throw new BusinessException("Sipariş bulunamadı.");

    private static Product RequireOrderable(RestaurantDbContext db, int productId)
    {
        var product = db.Products.Include(row => row.Category).SingleOrDefault(row => row.Id == productId)
            ?? throw new BusinessException("Ürün bulunamadı.");
        if (!product.IsActive || !product.Category.IsActive || product.Price <= 0)
            throw new BusinessException("Ürün ve kategorisi etkin, fiyatı pozitif olmalıdır.");
        return product;
    }
}
