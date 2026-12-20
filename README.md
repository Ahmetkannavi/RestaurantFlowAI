# RestaurantFlow AI

**Yapay Zeka Destekli Entegre Restoran ve Kafe Yönetim Sistemi**, ikinci sınıf Nesne Yönelimli Programlama dersi için C# ile geliştirilen bireysel bir Windows masaüstü projesidir.

## Mevcut durum

Dört projeli .NET 10 çözümü, boş Windows Forms ana penceresi ve SQLite veritabanı altyapısı hazır. İlk EF Core geçişi, beş alan modelinin şemasını ve tanıtım kayıtlarını oluşturur. Visual Studio başlangıç profili `RestaurantFlowAI.UI` projesini çalıştırır.

## Mimari

| Proje | Sorumluluk |
| --- | --- |
| `RestaurantFlowAI.Domain` | Restoran ve kafe yönetimine ait alan modelleri |
| `RestaurantFlowAI.Data` | SQLite ve Entity Framework Core ile veri erişimi |
| `RestaurantFlowAI.Business` | İş kuralları ve uygulama işlemleri |
| `RestaurantFlowAI.UI` | Windows Forms ekranları. DevExpress WinForms, nihai uygulama için zorunludur ve kurulumu ertelenmiştir. |

İş akışları ve ekranlar planlama aşamasındadır. Yapay zeka işlevleri için ML.NET kullanımı planlanmaktadır.

## Derleme ve çalıştırma

Windows üzerinde .NET 10 SDK gerekir. Visual Studio kullanıyorsanız Visual Studio 2026 ve **.NET masaüstü geliştirme** iş yükü ile `RestaurantFlowAI.sln` dosyasını açın.

```powershell
dotnet restore RestaurantFlowAI.sln
dotnet build RestaurantFlowAI.sln --no-restore
dotnet run --project RestaurantFlowAI.UI
```

## Veritabanını hazırlama

Depo kökünden aşağıdaki komutları çalıştırın.

```powershell
dotnet tool restore
dotnet ef database update --project RestaurantFlowAI.Data --startup-project RestaurantFlowAI.Data
```

Veritabanı `%LOCALAPPDATA%\RestaurantFlowAI\restaurantflowai.db` konumunda oluşturulur. İlk geçiş iki kategori, üç ürün ve üç masa örneği ekler. Komut tekrar çalıştırıldığında örnek kayıtlar çoğalmaz ve silinmiş örnekler geri yüklenmez.

- Fiyatlar C# tarafında `decimal`, SQLite'ta tam sayı kuruş olarak saklanır. Kuruş altı kesir içeren tutarlar reddedilir. Sipariş kalemi eklendiği andaki fiyatı saklar.
- Sipariş tarihleri UTC olarak saklanır. Masa doluluğu `ActiveOrders` üzerinden sorgulanır. Bir masada `Pending`, `Preparing` veya `Ready` durumunda aynı anda tek bir sipariş olabilir. `Order.Total` okunmadan önce siparişin tüm `Items` kayıtları yüklenmelidir.
- SQLite'ta bir geçiş `Orders` veya `OrderItems` tablosunu yeniden oluşturursa ilgili geçmiş koruma tetikleyicisini de yeniden kurun.

Geçici veritabanında şema, veri bütünlüğü ve kalıcılık denetimlerini çalıştırmak için `dotnet run --file tests/DatabaseSmoke.cs` komutunu kullanın.
