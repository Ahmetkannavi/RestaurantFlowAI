#:project ../RestaurantFlowAI.Data/RestaurantFlowAI.Data.csproj
#:property PublishAot=false

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RestaurantFlowAI.Data;
using RestaurantFlowAI.Domain;

var databasePath = Path.Combine(Path.GetTempPath(), $"RestaurantFlowAI-{Guid.NewGuid():N}.db");
var connectionString = new SqliteConnectionStringBuilder
{
    DataSource = databasePath,
    ForeignKeys = true,
    Pooling = false
}.ToString();
var options = new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlite(connectionString).Options;

try
{
    int orderId;
    int cancelledOrderId;
    using (var db = new RestaurantDbContext(options))
    {
        db.Database.Migrate();
        Check(db.Database.GetAppliedMigrations().First().EndsWith("_InitialCreate")
            && !db.Database.GetPendingMigrations().Any(), "Geçişler tamamlanmadı.");
        Check(db.Categories.Count() == 2 && db.Products.Count() == 3 && db.RestaurantTables.Count() == 3,
            "Tanıtım kayıtları eksik.");
        Check(db.Products.Include(product => product.Category).Single(product => product.Id == 1)
            .Category.Name == "İçecekler", "Ürün ve kategori ilişkisi yüklenemedi.");

        var product = db.Products.Find(1)!;
        product.Price = 0.10m;
        var order = new Order { RestaurantTableId = 1 };
        order.AddItem(product, 3);
        db.Orders.Add(order);
        db.SaveChanges();
        orderId = order.Id;
        Check(order.Total == 0.30m && db.ActiveOrders.Any(row => row.RestaurantTableId == 1),
            "Sipariş toplamı veya masa doluluğu hatalı.");

        using (var otherDb = new RestaurantDbContext(options))
        {
            foreach (var status in new[] { OrderStatus.Pending, OrderStatus.Preparing, OrderStatus.Ready })
            {
                if (status == OrderStatus.Preparing)
                    order.StartPreparation();
                if (status == OrderStatus.Ready)
                    order.MarkReady();
                db.SaveChanges();
                Reject(otherDb, $"""
                    INSERT INTO Orders (RestaurantTableId, CreatedAt, Status)
                    VALUES (1, {order.CreatedAt.Ticks}, {(int)OrderStatus.Pending})
                    """, "Aynı masaya ikinci açık sipariş eklendi.");
            }
        }

        Reject(db, $"UPDATE Orders SET Status = 3, ClosedAt = CreatedAt WHERE Id = {orderId}",
            "Ödeme yöntemsiz sipariş ödendi olarak kaydedildi.");
        Reject(db, $"UPDATE Orders SET Status = 3, ClosedAt = CreatedAt - 1, PaymentMethod = 0 WHERE Id = {orderId}",
            "Sipariş açılmadan önce kapatıldı.");
        Reject(db, $"UPDATE Orders SET Status = 42 WHERE Id = {orderId}", "Geçersiz sipariş durumu kaydedildi.");

        product.Price = 0.20m;
        order.Pay(PaymentMethod.Card, order.CreatedAt);
        db.SaveChanges();
        Check(!db.ActiveOrders.Any(row => row.RestaurantTableId == 1), "Ödeme sonrası masa boşalmadı.");

        var cancelled = new Order { RestaurantTableId = 1 };
        db.Orders.Add(cancelled);
        db.SaveChanges();
        cancelledOrderId = cancelled.Id;
        cancelled.Cancel(cancelled.CreatedAt);
        db.SaveChanges();
        Check(!db.ActiveOrders.Any(row => row.RestaurantTableId == 1), "İptal sonrası masa boşalmadı.");
    }

    using (var db = new RestaurantDbContext(options))
    {
        db.Database.Migrate();
        Check(db.Database.GetAppliedMigrations().Any(name => name.EndsWith("_ProtectOrderHistory")) && db.Categories.Count() == 2
            && db.Products.Count() == 3 && db.RestaurantTables.Count() == 3, "Tanıtım kayıtları çoğaldı.");
        Check(db.Orders.AsNoTracking().Single(order => order.Id == orderId).Total == 0.30m,
            "Kalemler açıkça istenmediğinde sipariş toplamı kayboldu.");
        var paid = db.Orders.Include(order => order.RestaurantTable)
            .Include(order => order.Items).ThenInclude(item => item.Product).Single(order => order.Id == orderId);
        var item = paid.Items.Single();
        Check(paid.RestaurantTable.TableNumber == 1 && paid.Status == OrderStatus.Paid
            && paid.PaymentMethod == PaymentMethod.Card && paid.CreatedAt.Kind == DateTimeKind.Utc
            && paid.ClosedAt?.Kind == DateTimeKind.Utc && paid.Total == 0.30m
            && item.UnitPrice == 0.10m && item.Product.Price == 0.20m,
            "Veritabanı yeniden açıldığında ilişkiler, tarihler veya fiyat geçmişi hatalı.");

        Reject(db, $"DELETE FROM OrderItems WHERE Id = {item.Id}", "Kapanmış siparişin kalemi silindi.");
        Reject(db, $"DELETE FROM Orders WHERE Id = {cancelledOrderId}", "Kalemsiz kapanmış sipariş silindi.");
        Reject(db, $"DELETE FROM Products WHERE Id = {item.ProductId}", "Siparişteki ürün silindi.");
        Reject(db, $"DELETE FROM RestaurantTables WHERE Id = {paid.RestaurantTableId}", "Sipariş geçmişi olan masa silindi.");
        Reject(db, $"DELETE FROM Categories WHERE Id = {item.Product.CategoryId}", "Ürünü olan kategori silindi.");
        Reject(db, $"UPDATE OrderItems SET Quantity = 4 WHERE Id = {item.Id}", "Ödenen siparişin tutarı değişti.");
        Reject(db, $"UPDATE Orders SET PaymentMethod = 0 WHERE Id = {orderId}", "Ödenen siparişin yöntemi değişti.");
        Reject(db, $"INSERT INTO OrderItems (OrderId,ProductId,Quantity,UnitPriceCents) VALUES ({orderId},1,1,10)",
            "Kapanmış siparişe kalem eklendi.");
        var pending = new Order { RestaurantTableId = 1 };
        db.Orders.Add(pending);
        db.SaveChanges();
        Reject(db, $"INSERT INTO OrderItems (OrderId,ProductId,Quantity,UnitPriceCents) VALUES ({pending.Id},1,0,10)",
            "Sıfır adet kabul edildi.");
        Reject(db, $"UPDATE Products SET PriceCents = 1.5 WHERE Id = {item.ProductId}", "Kesirli kuruş kaydedildi.");
        Reject(db, $"UPDATE Products SET PriceCents = -1 WHERE Id = {item.ProductId}", "Negatif fiyat kaydedildi.");
        Reject(db, $"UPDATE Products SET CategoryId = -1 WHERE Id = {item.ProductId}", "Geçersiz kategori kabul edildi.");
        Reject(db, $"INSERT INTO Categories (Name, IsActive) VALUES ({""}, 1)", "Boş kategori adı kaydedildi.");
        Reject(db, $"INSERT INTO Categories (Name, IsActive) VALUES ({"\u2009"}, 1)", "Yalnızca boşluk içeren ad kaydedildi.");
        Reject(db, $"INSERT INTO Categories (Name, IsActive) VALUES ({new string('Ş', 101)}, 1)", "Aşırı uzun ad kaydedildi.");
        Reject(db, $"INSERT INTO Categories (Name, IsActive) VALUES ({"İçecekler"}, 1)", "Kategori adı yinelendi.");
        Reject(db, $"INSERT INTO RestaurantTables (TableNumber, Capacity, IsActive) VALUES (1, 2, 1)", "Masa numarası yinelendi.");
        Reject(db, $"INSERT INTO RestaurantTables (TableNumber, Capacity, IsActive) VALUES (4, 0, 1)", "Sıfır kapasite kabul edildi.");

        item.Product.Price = long.MaxValue / 100m;
        db.SaveChanges();
        item.Product.Price = 0.001m;
        try
        {
            db.SaveChanges();
            throw new InvalidOperationException("Kuruş altı tutar EF Core üzerinden kabul edildi.");
        }
        catch (Exception error) when (error.GetBaseException() is ArgumentOutOfRangeException)
        {
        }
    }

    using (var db = new RestaurantDbContext(options))
    {
        Check(db.Products.Find(1)!.Price == long.MaxValue / 100m, "En büyük temsil edilebilir fiyat bozuldu.");
    }

    Console.WriteLine("Geçiş, tanıtım verileri, kalıcılık, kesin parasal hesap ve veritabanı kısıtları doğrulandı.");
}
finally
{
    File.Delete(databasePath);
}

static void Check(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

static void Reject(RestaurantDbContext db, FormattableString sql, string message)
{
    try
    {
        db.Database.ExecuteSqlInterpolated(sql);
        throw new InvalidOperationException(message);
    }
    catch (SqliteException error) when (error.SqliteErrorCode == 19)
    {
    }
}
