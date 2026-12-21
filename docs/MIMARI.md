# Uygulama mimarisi

Dört üretim projesi ve bir xUnit test projesi vardır. Oklar doğrudan proje başvurularını gösterir.

```mermaid
flowchart LR
    UI["UI · Windows Forms"] --> Business["Business · Servisler ve ML.NET"]
    UI --> Domain["Domain · Modeller ve kurallar"]
    Business --> Domain
    Business --> Data["Data · EF Core ve SQLite"]
    Data --> Domain
    Tests["RestaurantFlowAI.Tests"] --> Business
```

- **Domain** sipariş, kalem, kategori, ürün ve masayı tanımlar. Durum geçişleri, fiyat kopyası ve kuruş sınırları burada korunur. EF Core başvurusu yoktur.
- **Data** ilişkileri, kısıtları, parasal ve zamansal dönüşümleri, geçişleri ve SQLite konumunu yönetir.
- **Business** servis arayüzlerini, DTO'ları, iş akışlarını, zaman dilimini, istatistikleri ve yerel tahmini sunar. `RestaurantServices` açık kurucu bağımlılıklarıyla servisleri birleştirir.
- **UI** içinde `MainForm` bir `IDashboardService` alır. `RestaurantServices.CreateReadOnlyDashboard()` her okuma için `RestaurantDbContext.OpenReadOnly()` kullanır. Açılışta geçiş veya kayıt yazma yoktur. 008A ile `MainForm` ayrıca servis grubunu alır. Menü ve masa sayfalarında kullanıcı işlemleri yazabilir. Yalıtılmış testlerde panel de aynı geçici veritabanını okur. [Windows Forms önizlemesi](TASARIM_SISTEMI.md) lisans doğrulanana kadar koşullu DevExpress başvurusunu etkinleştirmez.
- **Tests** aynı servisleri geçici SQLite dosyaları ve denetlenebilir saatle çalıştırır. `tests/DatabaseSmoke.cs` ayrıca bağımsız bir dosya tabanlı .NET uygulamasıdır.

## İşlem sınırı

`RestaurantStore` her servis çağrısı için yeni bağlam açar. Okumalar izlemesizdir. Yazmalarda SQLite işlemi kontrollerden önce başlar. Tüm değişiklikler aynı bağlamda tek `SaveChanges` çağrısıyla kaydedilir ve işlem onaylanır. Hata durumunda işlem kapatılır, değişiklikler geri alınır. İş kuralları ve beklenen SQLite hataları Türkçe `BusinessException` ile bildirilir.

Kontrol paneli özetini aynı işlemde okur. ML.NET eğitiminde önce ödenen kayıtlar yerel güne göre toplanır. Eğitim sırasında veritabanı bağlantısı açık tutulmaz. Sentetik gösterim verisi doğrudan bellekte üretilir.
