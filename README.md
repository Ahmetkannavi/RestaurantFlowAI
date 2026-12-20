# RestaurantFlow AI

**Yapay Zeka Destekli Entegre Restoran ve Kafe Yönetim Sistemi**, ikinci sınıf Nesne Yönelimli Programlama dersi için C# ile geliştirilen bireysel bir Windows masaüstü projesidir.

## Mevcut durum

Dört projeli .NET 10 çözümü, proje başvuruları ve boş bir Windows Forms ana penceresi hazır. Tüm projelerde null atanabilir başvuru türleri etkin. Visual Studio başlangıç profili `RestaurantFlowAI.UI` projesini çalıştırır.

## Planlanan mimari

| Proje | Planlanan sorumluluk |
| --- | --- |
| `RestaurantFlowAI.Domain` | Restoran ve kafe yönetimine ait alan modelleri |
| `RestaurantFlowAI.Data` | SQLite ve Entity Framework Core ile veri erişimi |
| `RestaurantFlowAI.Business` | İş kuralları ve uygulama işlemleri |
| `RestaurantFlowAI.UI` | Windows Forms ekranları. DevExpress WinForms, nihai uygulama için zorunludur ve kurulumu ertelenmiştir. |

Yapay zeka işlevleri için ML.NET kullanımı planlanmaktadır. Alan modelleri, veri erişimi ve iş süreçleri sonraki aşamalarda geliştirilecektir.

## Derleme ve çalıştırma

Windows üzerinde .NET 10 SDK gerekir. Visual Studio kullanıyorsanız Visual Studio 2026 ve **.NET masaüstü geliştirme** iş yükü ile `RestaurantFlowAI.sln` dosyasını açın.

```powershell
dotnet restore RestaurantFlowAI.sln
dotnet build RestaurantFlowAI.sln --no-restore
dotnet run --project RestaurantFlowAI.UI
```
