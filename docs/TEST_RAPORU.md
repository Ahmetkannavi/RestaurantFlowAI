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
