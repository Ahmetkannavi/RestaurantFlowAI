# SQLite veritabanı

Varsayılan dosya `%LOCALAPPDATA%\RestaurantFlowAI\restaurantflowai.db`. EF Core SQLite ve Design paketleri ile depo içindeki `dotnet-ef` aracı 10.0.16 sürümündedir. Varsayılan bağlantı yabancı anahtar denetimini açar. Veritabanı ve günlük dosyaları Git dışında tutulur.

```mermaid
erDiagram
    Categories ||--o{ Products : "içerir"
    RestaurantTables ||--o{ Orders : "ağırladığı siparişler"
    Orders ||--o{ OrderItems : "içerir"
    Products ||--o{ OrderItems : "satış kalemleri"
    Categories {
        int Id PK
        string Name UK
        bool IsActive
    }
    Products {
        int Id PK
        int CategoryId FK
        string Name
        long PriceCents
        bool IsActive
    }
    RestaurantTables {
        int Id PK
        int TableNumber UK
        int Capacity
        bool IsActive
    }
    Orders {
        int Id PK
        int RestaurantTableId FK
        int TableNumberAtOpening
        long CreatedAt
        long ClosedAt
        int Status
        int PaymentMethod
    }
    OrderItems {
        int Id PK
        int OrderId FK
        int ProductId FK
        string ProductNameAtOrder
        int Quantity
        long UnitPriceCents
    }
```

## Kurulum ve yükseltme

Depo kökünde `dotnet tool restore` ve ardından `dotnet ef database update --project RestaurantFlowAI.Data --startup-project RestaurantFlowAI.Data` çalıştırılır. Aynı iş için uygulama katmanında `RestaurantServices.InitializeDatabase()` kullanılabilir. 007B önizlemesi bu çağrıyı yapmaz. `OpenReadOnly()` mevcut dosyayı `Mode=ReadOnly` ile açar. Dosya bulunamazsa panel hata gösterir. SQLite, WAL kipinde okuma sırasında da `-shm` ve `-wal` yardımcı dosyalarını oluşturabilir.

| Geçiş | İşlev |
| --- | --- |
| `20261220004555_InitialCreate` | Beş tablo, indeksler, denetimler, kapalı sipariş ve kalem silme engelleri. İçecekler, Tatlılar, Türk Kahvesi, Çay, Sütlaç ve üç masa örneğini bir kez ekler. |
| `20261220011824_ProtectOrderHistory` | Kapalı sipariş güncellemelerini, bekleme sonrası kalem değişikliklerini ve eski birim fiyatın değiştirilmesini engeller. |
| `20261220101155_PreserveOrderLabels` | Açılışta masa numarası, eklemede ürün adı saklanır. Eski satırlara geçiş anında bilinen değerler yazılır. İki güncelleme tetikleyicisi aynı işlem içinde yeniden kurulur. |

İlk geçişte satış örneği yoktur. Geçiş geçmişi sayesinde tekrar çalıştırma örnekleri çoğaltmaz. Kapanış ve ödeme yöntemi açık siparişlerde boştur. İptal kapanış zamanı gerektirir. Ödeme ayrıca geçerli bir yöntem gerektirir. Tarihler UTC olarak 100 nanosaniyelik .NET zaman birimlerinde saklanır.

`UX_Orders_ActiveTable` yalnızca 0, 1, 2 durumlarını kapsar. Masa numarası ve kategori adı benzersizdir. Ürün adı kategori içinde benzersizdir. Veritabanında ad eşitliği birebir, serviste Türkçe harf duyarsızlığıyla denetlenir. Tüm yabancı anahtarlarda silme kısıtlanır.

## Bakım

Kullanıcı verisi bulunan dosyanın yükseltmesi öncesinde tutarlı bir yedek alın. SQLite tablo yenilemeleri EF modelinde bulunmayan özel tetikleyicileri düşürebilir. `Orders` veya `OrderItems` yenilenirse silme, güncelleme, ekleme ve ad korumalarını yeniden kurun. İlk geçişten yükseltme testini ve bağımsız SQLite testini çalıştırın. Testler yalnızca geçici dosyalar üzerinde çalışır.
