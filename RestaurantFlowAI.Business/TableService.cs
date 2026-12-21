using RestaurantFlowAI.Data;
using RestaurantFlowAI.Domain;

namespace RestaurantFlowAI.Business;

public sealed record TableDto(int Id, int TableNumber, int Capacity, bool IsActive, int? ActiveOrderId)
{
    public bool IsOccupied => ActiveOrderId.HasValue;
    public bool IsAvailable => IsActive && !IsOccupied;
    public string StatusLabel => !IsActive ? "Pasif" : IsOccupied ? "Dolu" : "Müsait";
}

public interface ITableService
{
    int Create(int tableNumber, int capacity);
    void Update(int id, int tableNumber, int capacity);
    IReadOnlyList<TableDto> List();
    IReadOnlyList<TableDto> Available();
    IReadOnlyList<TableDto> Occupied();
    void SetActive(int id, bool active);
    void Delete(int id);
}

internal sealed class TableService(RestaurantStore store) : ITableService
{
    public int Create(int tableNumber, int capacity)
    {
        var table = new RestaurantTable();
        store.Write(db =>
        {
            Assign(db, table, tableNumber, capacity);
            db.RestaurantTables.Add(table);
        });
        return table.Id;
    }

    public void Update(int id, int tableNumber, int capacity) => store.Write(db =>
    {
        var table = Find(db, id);
        if (table.TableNumber != tableNumber && db.Orders.Any(order =>
            order.RestaurantTableId == id && order.TableNumberAtOpening == null))
            throw new BusinessException("Açılış masa numarası eksik olan siparişler nedeniyle masa numarası değiştirilemez.");
        Assign(db, table, tableNumber, capacity);
    });

    public IReadOnlyList<TableDto> List() => store.Read(db =>
        db.RestaurantTables.OrderBy(table => table.TableNumber)
            .Select(table => new TableDto(table.Id, table.TableNumber, table.Capacity, table.IsActive,
                db.ActiveOrders.Where(order => order.RestaurantTableId == table.Id)
                    .Select(order => (int?)order.Id).SingleOrDefault())).ToList());

    public IReadOnlyList<TableDto> Available() => List().Where(table => table.IsAvailable).ToList();
    public IReadOnlyList<TableDto> Occupied() => List().Where(table => table.IsOccupied).ToList();

    public void SetActive(int id, bool active) => store.Write(db =>
    {
        var table = Find(db, id);
        if (!active)
            RequireVacant(db, id);
        table.IsActive = active;
    });

    public void Delete(int id) => store.Write(db =>
    {
        var table = Find(db, id);
        if (db.Orders.Any(order => order.RestaurantTableId == id))
            throw new BusinessException("Sipariş kaydı bulunan masa silinemez.");
        db.RestaurantTables.Remove(table);
    });

    internal static void RequireVacant(RestaurantDbContext db, int id)
    {
        if (db.ActiveOrders.Any(order => order.RestaurantTableId == id))
            throw new BusinessException("Masada açık sipariş var.");
    }

    internal static RestaurantTable Find(RestaurantDbContext db, int id) =>
        db.RestaurantTables.Find(id) ?? throw new BusinessException("Masa bulunamadı.");

    private static void Assign(RestaurantDbContext db, RestaurantTable table, int number, int capacity)
    {
        if (number <= 0 || capacity <= 0)
            throw new BusinessException("Masa numarası ve kapasite sıfırdan büyük olmalıdır.");
        if (db.RestaurantTables.Any(row => row.Id != table.Id && row.TableNumber == number))
            throw new BusinessException("Bu masa numarası zaten kullanılıyor.");
        table.TableNumber = number;
        table.Capacity = capacity;
    }
}
