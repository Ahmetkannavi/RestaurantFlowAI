global using RestaurantFlowAI.Business;
global using RestaurantFlowAI.Domain;
global using Xunit;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RestaurantFlowAI.Data;

namespace RestaurantFlowAI.Tests;

public sealed class TestDatabase : IDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), $"RestaurantFlowAI-{Guid.NewGuid():N}.db");
    private readonly DbContextOptions<RestaurantDbContext> options;
    public RestaurantServices Services { get; }

    public TestDatabase()
    {
        var connection = new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true, Pooling = false };
        options = new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlite(connection.ToString()).Options;
        using var db = Open();
        db.Database.Migrate();
        Services = new RestaurantServices(Open);
    }

    public RestaurantDbContext Open() => new(options);

    public void Dispose() => File.Delete(path);
}
