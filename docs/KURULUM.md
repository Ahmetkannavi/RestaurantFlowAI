# Yerel kurulum ve çalıştırma

Bu belge yalnızca yetkili geliştirme bilgisayarı içindir. DevExpress değerlendirme
paketi ve lisans dosyaları depoya veya başka bir kişiye dağıtılmaz.

## Ön koşullar

- Windows ve .NET 10 SDK
- Visual Studio 2026 veya `dotnet` CLI
- Yetkili bir DevExpress 26.1.5 paket kaynağı

## Kaynaktan çalıştırma

1. Depoyu klonlayın ve `feature/backend-ai-integration` dalını seçin.
2. Yetkili DevExpress yerel paket kaynağını Visual Studio/NuGet ayarlarında etkinleştirin.
3. `dotnet restore RestaurantFlowAI.sln` komutunu çalıştırın.
4. `dotnet build RestaurantFlowAI.sln -c Release` ile derleyin.
5. `RestaurantFlowAI.UI/bin/Release/net10.0-windows/RestaurantFlowAI.UI.exe` dosyasını çalıştırın.

İlk çalıştırmada veritabanı `%LOCALAPPDATA%\RestaurantFlowAI` altında oluşturulur.
Kalıcı rol hesaplarını kurmak için README.md içindeki `--hesaplari-kur` yönergesini
kullanın. Parolaları kaynak dosyasına veya depoya yazmayın.

## Dağıtım durumu

Depoda Setup/MSI/WiX/ClickOnce paketi yoktur. DevExpress değerlendirme lisansının
yeniden dağıtım kısıtı nedeniyle bu sürüm için dağıtılabilir kurulum paketi
hazırlanmamıştır. Farklı bir bilgisayarda kurulum ancak geçerli DevExpress
geliştirme ve dağıtım hakkı doğrulandıktan sonra yapılabilir.
