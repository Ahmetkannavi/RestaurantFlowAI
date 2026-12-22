# Test raporu

20 Aralık 2026 tarihinde Windows x64 üzerinde .NET SDK 10.0.401, .NET 10.0.16, xUnit 2.9.3 ve Microsoft.NET.Test.Sdk 18.13.0 kullanıldı. Testler yerel SQLite dosyalarında yürütüldü.

| Doğrulama | Sonuç |
| --- | --- |
| Debug derlemesi | 0 uyarı, 0 hata |
| Release derlemesi | 0 uyarı, 0 hata |
| Debug xUnit | 25 geçti, 0 başarısız, 0 atlanan |
| Release xUnit | 25 geçti, 0 başarısız, 0 atlanan |
| Dosya tabanlı SQLite denetimi | Başarılı |
| EF Core model ve geçiş karşılaştırması | Bekleyen model değişikliği yok |
| Doğrudan ve geçişli paket taraması | Yapılandırılmış kaynaklarda bilinen açık bildirilmedi |

İki yapılandırma aynı 25 örneği çalıştırır. Bağımsız SQLite denetimi bu sayıya dahil değildir.

## Görev 007A doğrulaması

20 Aralık 2026 tarihinde `DevExpress.Win 26.1.5` başvurusuyla beş proje yeniden geri yüklendi. Artımlı derleme kapalıyken Debug ve Release derlemeleri 0 hata ve 0 uyarıyla tamamlandı. Her yapılandırmada 25 testin tamamı geçti. Bağımsız SQLite testi geçti ve EF Core bekleyen model değişikliği bildirmedi.

Her iki çalıştırılabilir dosya da beklenen Türkçe başlıklı ana pencereyi açtı, yanıt verdi ve 0 koduyla kapandı. Ayrı bir yükleme denetiminde .NET 10.0.16 altında `DevExpress.XtraGrid.GridControl` türünün Windows Forms denetimi olduğu doğrulandı. Ana forma geçici kontrol eklenmedi. Görsel tasarımcıda sürükle bırak işlemi ve ekran işlevleri bu denetimin dışında kaldı.

Yerel uygulama veritabanı salt okunur açıldı. Üç geçiş, dört yabancı anahtar, dört benzersiz indeks ve geçişlerdeki SQL ile eşleşen yedi tetikleyici bulundu. Bütünlük sonucu `ok`, yabancı anahtar ihlali sayısı 0. İki kategori, üç ürün, üç masa, sıfır sipariş ve sıfır kalem vardı. Yazma sınamaları geçici SQLite dosyalarında çalıştırıldı.

## Otomatik test kapsamı

| Test sınıfı | Sayı | Kapsam |
| --- | ---: | --- |
| `MenuTests` | 6 | Menü ve masa işlemleri, Unicode, yinelenen ad ve numara, kapasite ve fiyat sınırları |
| `WorkflowTests` | 5 | Nakit, kart, iki iptal durumu, kalem işlemleri, pasif ürünler, fiyat geçmişi ve yeniden açma |
| `DashboardTests` | 2 | Boş veri, gece yarısı, yedi gün, en çok satanlar ve ortalama hesap |
| `IntegrityTests` | 9 | İki bağlantıyla açılış ve ödeme yarışı, tetikleyici kaynaklı geri alma, yükseltme, geçmiş etiketleri, uç tutarlar, zaman ve geçersiz girişler |
| `ForecastTests` | 3 | ML.NET eğitimi ve tahmini, haftalık kıyas, gün ayrımı, sentetik yalıtım, eksik ve geçersiz seri |

## Yeniden çalıştırma

```powershell
dotnet tool restore
dotnet restore RestaurantFlowAI.sln
dotnet build RestaurantFlowAI.sln -c Debug --no-restore
dotnet test RestaurantFlowAI.sln -c Debug --no-build
dotnet build RestaurantFlowAI.sln -c Release --no-restore
dotnet test RestaurantFlowAI.sln -c Release --no-build
dotnet run --file tests/DatabaseSmoke.cs
dotnet ef migrations has-pending-model-changes --project RestaurantFlowAI.Data --no-build
dotnet list RestaurantFlowAI.sln package --vulnerable --include-transitive --no-restore
```

Test başına benzersiz dosya, açık yabancı anahtar denetimi ve kapalı bağlantı havuzu kullanılır. İkinci kalemde zorlanan hata ilk satırı ve sipariş başlığını birlikte geri alır. Geçiş sınaması ilk şemadaki ödenmiş bir hesabı son sürüme taşır. Tahmin için ödeme yolunu da geçici siparişlerle sınar. Üretim verisinde tahmin doğruluğu, grafik ekranlar ve yüksek yük bu sınamaların dışındadır.

## 008A · Son doğrulama

Debug ve Release derlemelerinde 0 hata, 0 uyarı. Her yapılandırmada aynı 25 xUnit testi geçti. Başarısız veya atlanan test yok. `DatabaseSmoke` başarılı, EF Core bekleyen model değişikliği bildirmedi. Etkin NuGet kaynaklarına göre doğrudan ve geçişli bağımlılıklarda bilinen açık raporlanmadı. Varsayılan UI çıktısında DevExpress ve veritabanı dosyası bulunmadı.

`UiSmoke` ile `ManagementSmoke` 120 DPI ve 96 DPI benzetiminde geçti. Ek test, gerçek WinForms denetimlerini yalıtılmış SQLite ile çalıştırır. Kategori ve ürün ekleme, düzenleme, Türkçe arama, yinelenen ad, negatif fiyat, kuruş altı giriş, etkinlik ve süzgeçler denetlendi. Masa numarası, kapasite, dolu masa engelleri, ödeme sonrası uygunluk, ilişkili kayıtların silinme engelleri ve panele dönüşte sayıların yenilenmesi doğrulandı. Geçmişe bağlı silme reddi doğrudan servis düzeyinde de denendi.

```powershell
dotnet run --file tests/ManagementSmoke.cs
dotnet run --file tests/ManagementSmoke.cs -- --96dpi
```

## 008B · Rol, operasyon ve bütünlük sınamaları

Debug ve Release derlemeleri sıfır hata ve uyarıyla tamamlandı. Her yapılandırmada 28 xUnit testi geçti ve test atlanmadı. RoleSmoke, OperationsSmoke, UiSmoke ve ManagementSmoke %125 ile %100 benzetiminde çalıştırıldı. DatabaseSmoke geçişleri, geçmişi ve parasal doğruluğu doğruladı. EF Core bekleyen model değişikliği bildirmedi.

RoleAccountTests üç sabit hesabı, yanlış parola ve rol reddini, eski kullanıcı adı reddini, servis düzeyinde erişim engelini, kapatılmış oturumu, değişen fiyat ve geçersiz adedi, iki ürünlü siparişi, mutfak geçişlerini, çift ödeme engelini, iptali ve ciroyu doğrular. Gerçek masaüstü senaryosu ayrı SQLite dosyasında tamamlandı.

Asıl veritabanı salt okunur denetlendi. SQLite bütünlük sonucu `ok`, yabancı anahtar hatası 0, uygulanmış geçiş sayısı 3 ve tetikleyici sayısı 7. Dosya SHA-256 değeri denetim öncesi ve sonrası aynı kaldı.
