using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RestaurantFlowAI.Domain;

namespace RestaurantFlowAI.Data;

public sealed class RestaurantDbContext(DbContextOptions<RestaurantDbContext> options) : DbContext(options)
{
    private const int NameLimit = 100;
    private static readonly string NameConstraint =
        $"""length("Name") BETWEEN 1 AND {NameLimit} AND instr("Name", char(0)) = 0 AND "Name" = trim("Name", char(9,10,11,12,13,32,133,160,5760,8192,8193,8194,8195,8196,8197,8198,8199,8200,8201,8202,8232,8233,8239,8287,12288))""";
    private static readonly string ActiveStatusValues =
        $"{(int)OrderStatus.Pending}, {(int)OrderStatus.Preparing}, {(int)OrderStatus.Ready}";

    private static readonly ValueConverter<decimal, long> MoneyConverter =
        new(value => ToCents(value), value => value / 100m);

    private static readonly ValueConverter<DateTime, long> UtcConverter =
        new(value => ToUtcTicks(value), value => new DateTime(value, DateTimeKind.Utc));

    public RestaurantDbContext() : this(CreateDefaultOptions())
    {
    }

    public static RestaurantDbContext OpenReadOnly() => new(CreateDefaultOptions(readOnly: true));

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<RestaurantTable> RestaurantTables => Set<RestaurantTable>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public IQueryable<Order> ActiveOrders => Orders.Where(order =>
        order.Status == OrderStatus.Pending ||
        order.Status == OrderStatus.Preparing ||
        order.Status == OrderStatus.Ready);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories", table =>
            {
                table.HasCheckConstraint("CK_Categories_Name", NameConstraint);
                table.HasCheckConstraint("CK_Categories_IsActive", "\"IsActive\" IN (0, 1)");
            });
            entity.Property(category => category.Name).IsRequired().HasMaxLength(NameLimit);
            entity.HasIndex(category => category.Name).IsUnique();
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products", table =>
            {
                table.HasCheckConstraint("CK_Products_Name", NameConstraint);
                table.HasCheckConstraint("CK_Products_Price", """typeof("PriceCents") = 'integer' AND "PriceCents" >= 0""");
                table.HasCheckConstraint("CK_Products_IsActive", "\"IsActive\" IN (0, 1)");
            });
            entity.Property(product => product.Name).IsRequired().HasMaxLength(NameLimit);
            entity.Property(product => product.Price).HasColumnName("PriceCents").HasConversion(MoneyConverter);
            entity.HasIndex(product => new { product.CategoryId, product.Name }).IsUnique();
            entity.HasOne(product => product.Category).WithMany(category => category.Products)
                .HasForeignKey(product => product.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RestaurantTable>(entity =>
        {
            entity.ToTable("RestaurantTables", table =>
            {
                table.HasCheckConstraint("CK_RestaurantTables_TableNumber", PositiveInt("TableNumber"));
                table.HasCheckConstraint("CK_RestaurantTables_Capacity", PositiveInt("Capacity"));
                table.HasCheckConstraint("CK_RestaurantTables_IsActive", "\"IsActive\" IN (0, 1)");
            });
            entity.HasIndex(restaurantTable => restaurantTable.TableNumber).IsUnique();
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders", table =>
            {
                table.HasCheckConstraint("CK_Orders_CreatedAt",
                    $"""typeof("CreatedAt") = 'integer' AND "CreatedAt" BETWEEN 0 AND {DateTime.MaxValue.Ticks}""");
                table.HasCheckConstraint("CK_Orders_ClosedAt",
                    $"\"ClosedAt\" IS NULL OR (typeof(\"ClosedAt\") = 'integer' AND \"ClosedAt\" BETWEEN \"CreatedAt\" AND {DateTime.MaxValue.Ticks})");
                table.HasCheckConstraint("CK_Orders_StatusAndPayment",
                    $"""
                    ("Status" IN ({ActiveStatusValues}) AND "ClosedAt" IS NULL AND "PaymentMethod" IS NULL)
                    OR ("Status" = {(int)OrderStatus.Paid} AND "ClosedAt" IS NOT NULL
                        AND "PaymentMethod" IS NOT NULL AND "PaymentMethod" IN ({(int)PaymentMethod.Cash}, {(int)PaymentMethod.Card}))
                    OR ("Status" = {(int)OrderStatus.Cancelled} AND "ClosedAt" IS NOT NULL AND "PaymentMethod" IS NULL)
                    """);
            });
            entity.Property(order => order.CreatedAt).HasConversion(UtcConverter);
            entity.Property(order => order.ClosedAt).HasConversion(UtcConverter);
            entity.Ignore(order => order.Total);
            entity.Navigation(order => order.Items).AutoInclude();
            entity.HasIndex(order => order.RestaurantTableId)
                .HasDatabaseName("UX_Orders_ActiveTable")
                .IsUnique()
                .HasFilter($"\"Status\" IN ({ActiveStatusValues})");
            entity.HasIndex(order => order.RestaurantTableId, "IX_Orders_RestaurantTableId");
            entity.HasOne(order => order.RestaurantTable).WithMany(restaurantTable => restaurantTable.Orders)
                .HasForeignKey(order => order.RestaurantTableId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("OrderItems", table =>
            {
                table.HasCheckConstraint("CK_OrderItems_Quantity", PositiveInt("Quantity"));
                table.HasCheckConstraint("CK_OrderItems_UnitPrice", """typeof("UnitPriceCents") = 'integer' AND "UnitPriceCents" >= 0""");
            });
            entity.Property(item => item.UnitPrice).HasColumnName("UnitPriceCents").HasConversion(MoneyConverter);
            entity.HasOne(item => item.Order).WithMany(order => order.Items)
                .HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.Product).WithMany()
                .HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static string PositiveInt(string column) =>
        $"""typeof("{column}") = 'integer' AND "{column}" BETWEEN 1 AND {int.MaxValue}""";

    private static long ToCents(decimal value)
    {
        // SQLite'ta tutarlar tam sayı olarak tutulur. Kuruş altındaki değerler reddedilir.
        if (value < 0m || value > Money.MaxAmount || decimal.Round(value, 2) != value)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Tutar geçerli aralıkta olmalı ve en fazla iki ondalık basamak içermelidir.");
        }

        return (long)(value * 100m);
    }

    private static long ToUtcTicks(DateTime value) =>
        value.Kind == DateTimeKind.Utc
            ? value.Ticks
            : throw new ArgumentException("Sipariş tarihleri UTC olmalıdır.", nameof(value));

    private static DbContextOptions<RestaurantDbContext> CreateDefaultOptions(bool readOnly = false)
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(localAppData))
        {
            throw new InvalidOperationException("Yerel uygulama verileri dizini bulunamadı.");
        }

        var directory = Path.Combine(localAppData, "RestaurantFlowAI");
        if (!readOnly)
            Directory.CreateDirectory(directory);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(directory, "restaurantflowai.db"),
            Mode = readOnly ? SqliteOpenMode.ReadOnly : SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true
        };

        return new DbContextOptionsBuilder<RestaurantDbContext>()
            .UseSqlite(connectionString.ToString())
            .Options;
    }
}
