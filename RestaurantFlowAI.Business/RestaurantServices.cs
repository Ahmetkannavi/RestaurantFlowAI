using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RestaurantFlowAI.Data;
using RestaurantFlowAI.Domain;

namespace RestaurantFlowAI.Business;

public sealed class RestaurantServices
{
    private readonly RestaurantStore store;

    public void InitializeDatabase() => store.Initialize();

    public static IDashboardService CreateReadOnlyDashboard() =>
        new DashboardService(new RestaurantStore(RestaurantDbContext.OpenReadOnly), TimeProvider.System);

    public ICategoryService Categories { get; }
    public IProductService Products { get; }
    public ITableService Tables { get; }
    public IOrderService Orders { get; }
    public IKitchenService Kitchen { get; }
    public IPaymentService Payments { get; }
    public IDashboardService Dashboard { get; }
    public ISalesForecastService Forecasts { get; }

    public RestaurantServices(Func<RestaurantDbContext>? createContext = null, TimeProvider? clock = null)
    {
        store = new RestaurantStore(createContext ?? (() => new RestaurantDbContext()));
        Categories = new CategoryService(store);
        Products = new ProductService(store);
        Tables = new TableService(store);
        clock ??= TimeProvider.System;
        var workflow = new OrderWorkflow(store, clock);
        Orders = workflow;
        Kitchen = workflow;
        Payments = workflow;
        Dashboard = new DashboardService(store, clock);
        Forecasts = new SalesForecastService(store, clock);
    }
}

public sealed class BusinessException(string message, Exception? inner = null) : Exception(message, inner);

// Her çağrı kendi bağlamını kullanır. Yazma kilidi, kurallar okunmadan önce alınır.
internal sealed class RestaurantStore(Func<RestaurantDbContext> createContext)
{
    public void Initialize() => Execute(db =>
    {
        db.Database.Migrate();
        return true;
    });

    public T Read<T>(Func<RestaurantDbContext, T> query) => Execute(db =>
    {
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        return query(db);
    });

    public void Write(Action<RestaurantDbContext> change) => Execute(db =>
    {
        using var transaction = db.Database.BeginTransaction();
        change(db);
        db.SaveChanges();
        transaction.Commit();
        return true;
    });

    private T Execute<T>(Func<RestaurantDbContext, T> operation)
    {
        try
        {
            using var db = createContext();
            return operation(db);
        }
        catch (OrderRuleException error)
        {
            throw new BusinessException(error.Message, error);
        }
        catch (Exception error) when (error.GetBaseException() is SqliteException)
        {
            var cause = (SqliteException)error.GetBaseException();
            var message = cause.SqliteErrorCode switch
            {
                5 or 6 => "Veritabanı meşgul. Lütfen yeniden deneyin.",
                19 => "İşlem kayıt bütünlüğünü bozuyor. Bilgileri yenileyip tekrar deneyin.",
                _ => "Veritabanı işlemi tamamlanamadı. Dosya erişimini ve geçişleri denetleyin."
            };
            throw new BusinessException(message, error);
        }
        catch (DbUpdateConcurrencyException error)
        {
            throw new BusinessException("Kayıt başka bir işlemle değişti. Listeyi yenileyin.", error);
        }
    }
}
