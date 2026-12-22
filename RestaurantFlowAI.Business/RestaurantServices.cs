using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RestaurantFlowAI.Data;
using RestaurantFlowAI.Domain;

namespace RestaurantFlowAI.Business;

public sealed class RestaurantServices
{
    private readonly RestaurantStore store;

    public void InitializeDatabase() => store.Initialize();

    public ICategoryService Categories { get; }
    public IProductService Products { get; }
    public ITableService Tables { get; }
    public IOrderService Orders { get; }
    public IKitchenService Kitchen { get; }
    public IPaymentService Payments { get; }
    public IDashboardService Dashboard { get; }
    public ISalesForecastService Forecasts { get; }

    internal RestaurantServices(Func<RestaurantDbContext>? createContext = null, TimeProvider? clock = null,
        RestaurantSession? session = null)
    {
        var open = createContext ?? (() => new RestaurantDbContext());
        void Admin() => session?.Require(StaffRole.Administrator);
        void Sales() => session?.Require(StaffRole.Administrator, StaffRole.Waiter);
        void KitchenAccess() => session?.Require(StaffRole.Administrator, StaffRole.Cook);
        store = new RestaurantStore(open, Admin, Admin);
        var menu = new RestaurantStore(open, Sales, Admin);
        Categories = new CategoryService(menu);
        Products = new ProductService(menu);
        Tables = new TableService(menu);
        clock ??= TimeProvider.System;
        var workflow = new OrderWorkflow(new RestaurantStore(open), clock, Sales, KitchenAccess, Admin);
        Orders = workflow;
        Kitchen = workflow;
        Payments = workflow;
        Dashboard = new DashboardService(store, clock);
        Forecasts = new SalesForecastService(store, clock, Admin);
    }
}

public sealed class BusinessException(string message, Exception? inner = null) : Exception(message, inner);

// Her çağrı kendi bağlamını kullanır. Yazma kilidi, kurallar okunmadan önce alınır.
internal sealed class RestaurantStore(Func<RestaurantDbContext> createContext,
    Action? requireRead = null, Action? requireWrite = null)
{
    public void Initialize()
    {
        requireWrite?.Invoke();
        Execute(db => { db.Database.Migrate(); return true; });
    }

    public T Read<T>(Func<RestaurantDbContext, T> query)
    {
        requireRead?.Invoke();
        return Execute(db =>
        {
            db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
            return query(db);
        });
    }

    public void Write(Action<RestaurantDbContext> change)
    {
        requireWrite?.Invoke();
        Execute(db =>
        {
            using var transaction = db.Database.BeginTransaction();
            change(db);
            db.SaveChanges();
            transaction.Commit();
            return true;
        });
    }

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
