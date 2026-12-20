# RestaurantFlow AI

**Yapay Zeka Destekli Entegre Restoran ve Kafe Yönetim Sistemi**, ikinci sınıf Nesne Yönelimli Programlama dersi için C# ile geliştirilen bireysel Windows masaüstü projesidir.

## Çalışan işlevler

Menü ve masa yönetimi, sipariş, mutfak, yerel ödeme kaydı ve kontrol paneli servisleri SQLite üzerinde çalışır. ML.NET ile günlük ciro tahmini için ödenmiş sipariş geçmişi veya açıkça seçilen sentetik gösterim kullanılabilir.

**Ekran durumu** — Visual Studio başlangıç projesi `RestaurantFlowAI.UI` boş bir Windows Forms ana penceresi açar. Zorunlu DevExpress kurulumu ve grafik ekranların servislere bağlanması sonraki aşamadadır.

## Derleme ve sınama

Windows, .NET 10 SDK ve Visual Studio 2026 için .NET masaüstü geliştirme iş yükü kullanılır. Çözüm dosyası `RestaurantFlowAI.sln` dört üretim projesini ve xUnit test projesini içerir.

```powershell
dotnet tool restore
dotnet restore RestaurantFlowAI.sln
dotnet build RestaurantFlowAI.sln
dotnet test RestaurantFlowAI.sln --no-build
dotnet run --file tests/DatabaseSmoke.cs
```

Testler kendi geçici veritabanlarını oluşturur. Kullanıcı veritabanını ayrıca hazırlamak veya yükseltmek için depo kökünden aşağıdaki komutu çalıştırın.

```powershell
dotnet ef database update --project RestaurantFlowAI.Data --startup-project RestaurantFlowAI.Data
```

Varsayılan konum `%LOCALAPPDATA%\RestaurantFlowAI\restaurantflowai.db`. İlk kurulum iki kategori, üç ürün ve üç masa ekler. Yeniden çalıştırma bu kayıtları çoğaltmaz. Boş ana pencereyi açmak için `dotnet run --project RestaurantFlowAI.UI` kullanılır.

## Belgeler

- [MVP ve kapsam](MVP.md) · [Geliştirme durumu](docs/GELISTIRME_DURUMU.md)
- [Mimari](docs/MIMARI.md) · [OOP ilkeleri](docs/OOP_PRENSIPLERI.md) · [Veritabanı](docs/VERITABANI.md)
- [İş kuralları](docs/IS_KURALLARI.md) · [Satış tahmini ve ölçümler](docs/YAPAY_ZEKA.md)
- [Test raporu](docs/TEST_RAPORU.md) · [Teknik borç](docs/TEKNIK_BORC.md) · [UI entegrasyon rehberi](docs/UI_ENTEGRASYON_REHBERI.md)
