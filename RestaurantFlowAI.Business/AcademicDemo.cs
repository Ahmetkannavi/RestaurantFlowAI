using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RestaurantFlowAI.Data;

namespace RestaurantFlowAI.Business;

public sealed class AcademicDemo
{
    private readonly DbContextOptions<RestaurantDbContext> options;
    private readonly string databasePath;
    public RoleAccounts Accounts { get; }
    public bool IsAvailable => Accounts.IsConfigured && File.Exists(databasePath);

    public AcademicDemo() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RestaurantFlowAI", "AkademikGosterim")) { }

    internal AcademicDemo(string directory)
    {
        databasePath = Path.Combine(directory, "restaurantflowai-demo.db");
        var connection = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true,
            Pooling = false
        };
        options = new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlite(connection.ToString()).Options;
        Accounts = new RoleAccounts(Path.Combine(directory, "role-accounts.json"), Open);
    }

    public void Provision(string administrator, string waiter, string cook)
    {
        Accounts.Initialize(administrator, waiter, cook);
        new RestaurantServices(Open).InitializeDatabase();
    }

    private RestaurantDbContext Open() => new(options);
}
