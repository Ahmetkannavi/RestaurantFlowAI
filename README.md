# RestaurantFlow AI

**Yapay Zeka Destekli Entegre Restoran ve Kafe Yönetim Sistemi**, ikinci sınıf Nesne Yönelimli Programlama dersi için C# ile geliştirilen bireysel Windows masaüstü projesidir.

## Çalışan işlevler

Menü ve masa yönetimi, sipariş, mutfak, yerel ödeme kaydı ve kontrol paneli servisleri SQLite üzerinde çalışır. ML.NET ile günlük ciro tahmini için ödenmiş sipariş geçmişi veya açıkça seçilen sentetik gösterim kullanılabilir.

**008B masaüstü uygulaması** — Yönetici, garson ve aşçı kendi ortak rol hesabıyla giriş yapar. Yönetici mevcut paneli, yönetim ekranlarını ve operasyonları açar. Garson sipariş ve ödeme ekranlarını, aşçı mutfak ekranını kullanır. F5 verileri yeniler. Yönetici, **Yapay Zeka** ekranında veri kaynağını seçip **Tahmini Çalıştır** düğmesiyle günlük ciro tahminini alabilir.

**Veri güvenliği** — Normal çalıştırmada yönetim ekranları yerel veritabanına yazar. Önce kurulum geçişlerini tamamlayın. Denemelerde aşağıdaki geçici veritabanı sınamalarını kullanın.

- Menüde Ürünler ve Kategoriler arasında geçin. Ürün listesinin üzerindeki Tümü ve veritabanından gelen kategori düğmeleriyle bölümler arasında geçin. Seçili kategori kırmızı görünür. Adla arama ve durum filtresi seçilen kategoriyle birlikte çalışır. Satırı seçerek düzenleyin, pasife alın, etkinleştirin veya silin. Fiyatı örneğin 49,95 biçiminde girin.
- Masalarda durum süzgecini kullanıp bir kart seçin. Dolu masada Düzenle ile numara ve kapasiteyi güncelleyebilirsiniz. Siparişin açılış numarası saklanır. Masayı Boşalt, bekleyen veya hazırlanan sipariş için tutarı göstererek iptal onayı ister. Hazır siparişin hesabı ödeme ekranında önceden seçilir. Geçerli ödeme masayı otomatik boşaltır. Dolu masada silme ve pasife alma kapalıdır. Sipariş geçmişi olan kayıtları silmek yerine pasife alabilirsiniz.

## Yerel rol hesapları

Veritabanı kurulumundan sonra aşağıdaki ilk komutla yerel hesapları bir kez kurun. Yönetici için `yonetici`, garson için `garson`, aşçı için `asci` kullanılır. Her rol için 12–128 karakterli farklı bir parola belirleyin. Kurulum mevcut hesap dosyasının üzerine yazmaz.

```powershell
dotnet run --project .\RestaurantFlowAI.UI\RestaurantFlowAI.UI.csproj -c Release -- --hesaplari-kur
dotnet run --project .\RestaurantFlowAI.UI\RestaurantFlowAI.UI.csproj -c Release
dotnet run --file tests/OperationsSmoke.cs
```

Son komut otomatik operasyon sınamasını geçici SQLite dosyasında çalıştırır. Yerel akademik gösterim için masaüstündeki **RestaurantFlow AI - Akademik Gösterim** kısayolunu kullanın. Gösterim ayrı hesap ve SQLite dosyaları kullanır. Gösterim başlığı pencerenin üstünde görünür. Uygulama doğrudan açıldığında kalıcı hesaplar henüz kurulmadıysa ve gösterim hazırsa aynı ayrı akademik ortam açılır. Kalıcı kurulum tamamlandığında doğrudan başlatma kalıcı hesaplara döner.

Ortak rol hesapları akademik gösterim içindir. Kişi bazında işlem sahipliği sağlamaz.

## DevExpress ve lisans

UI projesi `net10.0-windows` hedefindedir. Release yapılandırmasında `DevExpress.Win 26.1.5` ve `DevExpress.Win.Grid 26.1.5` başvuruları etkinleşir. Menü Yönetimi ekranı gerçek `GridControl` ve `GridView` kullanır. Debug yapılandırması standart Windows Forms önizlemesini korur. Doğrulanan bilgisayarda `DevExpress 26.1 Local` NuGet kaynağı ve çevrimdışı paketler kuruludur. Başka bir makinede DevExpress geri yüklemesi için aynı sürüme erişebilen yetkili bir paket kaynağı gerekir. Çalışma zamanı paketi ile Visual Studio tasarımcı desteği ayrı değerlendirilir. [Paket açıklaması](https://www.nuget.org/packages/DevExpress.Win/26.1.5) · [Uyumluluk tablosu](https://docs.devexpress.com/WindowsForms/401191/dotnet-core-support)

20 Aralık 2026 denetiminde DevExpress lisans penceresi deneme bitişini **18 Ocak 2027** olarak gösterdi. Bu tarih denetlenen kuruluma aittir. WinForms sözleşmesinin 1.4 maddesi 30 günlük kullanımı değerlendirmeyle sınırlar. Deneme kapsamında uygulama oluşturmak, yazılım projesine başlamak ve paket dosyalarını yeniden dağıtmak yasaktır. DevExpress ile geliştirmeden önce geçerli geliştirme hakkı doğrulanmalıdır. Teslimde DLL, NuGet paketi, lisans dosyası ve erişim bilgilerini paylaşmayın. [WinForms lisans sözleşmesi](https://www.devexpress.com/Support/EULAs/pdf/devexpress-eula-winforms.pdf#page=2)

## Derleme ve sınama

Windows, .NET 10 SDK ve Visual Studio 2026 için .NET masaüstü geliştirme iş yükü kullanılır. Çözüm dosyası `RestaurantFlowAI.sln` dört üretim projesini ve xUnit test projesini içerir.

```powershell
dotnet tool restore
dotnet restore RestaurantFlowAI.sln
dotnet build RestaurantFlowAI.sln
dotnet test RestaurantFlowAI.sln --no-build
dotnet run --file tests/DatabaseSmoke.cs
dotnet run --file tests/RoleSmoke.cs
dotnet run --file tests/UiSmoke.cs
dotnet run --file tests/ManagementSmoke.cs
```

Testler kendi geçici veritabanlarını oluşturur. Önizleme geçiş çalıştırmaz. İlk kurulum için aşağıdaki komutu depo kökünden çalıştırın. Mevcut bir dosyayı yükseltmeden önce yedek alın ve yedeği doğrulayın. Geçişler zaten uygulanmışsa bu adımı atlayın.

```powershell
dotnet ef database update --project RestaurantFlowAI.Data --startup-project RestaurantFlowAI.Data
```

Varsayılan konum `%LOCALAPPDATA%\RestaurantFlowAI\restaurantflowai.db`. İlk kurulum iki kategori, üç ürün ve üç masa ekler. Yeniden çalıştırma bu kayıtları çoğaltmaz. Önizlemeyi açmak için `dotnet run --project .\RestaurantFlowAI.UI\RestaurantFlowAI.UI.csproj -c Release` çalıştırın.

## Belgeler

- [Tasarım sistemi](docs/TASARIM_SISTEMI.md) · [Masaüstü sınamaları](docs/UI_TEST_RAPORU.md)
- [MVP ve kapsam](MVP.md) · [Geliştirme durumu](docs/GELISTIRME_DURUMU.md)
- [Mimari](docs/MIMARI.md) · [OOP ilkeleri](docs/OOP_PRENSIPLERI.md) · [Veritabanı](docs/VERITABANI.md)
- [İş kuralları](docs/IS_KURALLARI.md) · [Satış tahmini ve ölçümler](docs/YAPAY_ZEKA.md)
- [Test raporu](docs/TEST_RAPORU.md) · [Teknik borç](docs/TEKNIK_BORC.md) · [UI entegrasyon rehberi](docs/UI_ENTEGRASYON_REHBERI.md)
- [Yerel kurulum ve dağıtım kısıtları](docs/KURULUM.md)

Uygulama içinde PDF dışa aktarma özelliği bulunmamaktadır; Word proje raporunun
PDF'ye dönüştürülmesi uygulamanın PDF çıktısı olarak değerlendirilmez. Setup/MSI
paketi de lisans kısıtları nedeniyle üretilmemiştir.
