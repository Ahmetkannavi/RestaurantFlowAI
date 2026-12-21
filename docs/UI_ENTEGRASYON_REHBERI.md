# Windows Forms entegrasyonu

008A sürümünde Kontrol Paneli, Menü ve Masa Yönetimi standart Windows Forms ile çalışır. Dört ekran yer tutucudur. `DevExpress.Win 26.1.5` çalışma zamanı 007A aşamasında doğrulandı. Başvuru önizlemede kapalıdır. DevExpress geliştirme hakkı ve görsel tasarımcı desteği ayrıca doğrulanmalıdır. [Lisans](../README.md#devexpress-ve-lisans) · [Tasarım sistemi](TASARIM_SISTEMI.md)

## Modern Red Hospitality

Sonraki her UI uygulama görevinde yerel `frontend-design` ve `ui-ux-pro-max` becerilerini okuyup uygulayın. [007E görsel referansını](download.svg) ve [tasarım sistemini](TASARIM_SISTEMI.md) izleyin. Yazı tipi Segoe UI'dır.

| Yaklaşık pay | Kullanım |
| --- | --- |
| %60 | Genel zemin `#F5F5F5`, beyaz içerik yüzeyleri `#FFFFFF`, açık gri bölümler `#F5F5F5` |
| %30 | Antrasit `#202020`, ikincil metin `#737373`, kenarlıklar `#E5E5E5` |
| %10 | Birincil eylem ve seçili öğe gibi küçük vurgularda mat kırmızı `#B91C1C` |

Kırmızıyı geniş arka planlara yaymayın. Aşırı doygun renklerden, sert geçişlerden ve yorucu efektlerden kaçının. Durum renklerini seyrek kullanın. Örneğin masada “Dolu” veya “Müsait” metni de görünsün. İkincil metni beyaz yüzeyde kullanın ve her durumun kontrastını kontrol edin.

## Başlangıç ve yaşam süresi

Program önce antrasit rol seçimi penceresini açar. Yöneticiyim, Garsonum ve Aşçıyım kendi giriş durumu ekranlarını açar. Yönetici ekranındaki Yönetim Panelini Aç mevcut önizlemeye geçer. Kaydol, çalışan kaydının durumunu açıklar. Geri Dön veya Esc, rol seçimine döner.

Bu önizlemede kimlik doğrulama, hesap kaydı ve yönetici onayı bulunmaz. Gerçek formlar ilgili servisler hazır olduğunda eklenebilir. Rol ekranı veritabanına bağlanmaz. Pencerenin yerleşimini ve önizleme geçişini sınamak için `dotnet run --file tests/RoleSmoke.cs` çalıştırın. Elle inceleme için sonuna `-- --preview` ekleyin. Bu modda yönetim paneli geçici SQLite dosyasını kullanır.

Normal açılışta panel salt okunur `IDashboardService` kullanır. Yönetim ekranları `RestaurantServices` içinden yalnızca kategori, ürün ve masa servislerini alır. Geçici sınamada tüm sayfalar aynı yalıtılmış servis grubunu kullanır. Geçişler kendiliğinden uygulanmaz. Her servis çağrısı kendi bağlamını kapatır.

`ManagementPage` yenileme, seçim eylemleri ve işlem geri bildirimini paylaşır. `EditDialog` kullanıcı girdisini UI iş parçacığında okur. Servis işlemleri arka planda çalışır. Ad ve fiyat kuralları servistedir. Etkinlik ayrı bir eylemdir. Kategori pasifken ürünün kendi seçimi korunur. Ürün filtresi ürünün etkinlik alanına bakar. Satışa engel kategori ayrıca belirtilir.

`TablePage` doluluğu `ActiveOrderId` ile gösterir. Numara düzenlemesi siparişin açılış numarasını değiştirmez. Masayı Boşalt seçili masanın açık siparişini yeniden okur ve iptale uygun hesabı açık onayla `CancelConfirmed` üzerinden kapatır. Hazır siparişin ödemesi için 008B’de aynı sipariş kimliğini ödeme ekranına iletin. Başarılı işlem sonrası masa listesi ve pano yeniden okunur.

Aşağıdaki örnek servisleri gösterir.

```csharp
using RestaurantFlowAI.Business;
using RestaurantFlowAI.Domain;

var app = new RestaurantServices();
IDashboardService panel = app.Dashboard;
var summary = panel.Get();
var categories = app.Categories.List();
var menu = app.Products.List(categoryId: categories.First().Id);
var tables = app.Tables.Available();
```

İlk örnek tanıtım verileri olan bir kurulum içindir. Boş listelerde seçimi ve ilgili düğmeleri devre dışı bırakın. Masa numarası ile kayıt kimliğini ayrı tutun.

| Ekran | Sözleşme ve başlıca çağrılar |
| --- | --- |
| Kontrol Paneli | `IDashboardService.Get()` ile tek seferde özet, son siparişler, çok satanlar ve yedi günlük seri |
| Menü Yönetimi | `ICategoryService`, `IProductService` için `List`, `Create`, `Update`, `SetActive`, `Delete`. Fiyat için `SetPrice`, satışa uygunluk için `CanOrder` |
| Masa Yönetimi | `ITableService.List/Available/Occupied`, `Create/Update/SetActive/Delete`. Dolu masada `ActiveOrderId` ile siparişe geçiş |
| Sipariş Yönetimi | `IOrderService.Open/Add/ChangeQuantity/Remove/Get/Cancel`, `ActiveForTable/Active/History` |
| Mutfak Ekranı | `IKitchenService.List(status)`, `Start`, `MarkReady` |
| Ödeme ve Hesap | `IPaymentService.Bill`, `Pay` |
| Yapay Zeka | `ISalesForecastService.ForecastToday()` veya kullanıcının açık seçimiyle `ForecastDemo()` |

Liste ekranı için `RecordGrid`, arama için `Feedback.Field`, satır doğrulaması için `Feedback.ValidateField` kullanılır. Silme işleminde önce `Feedback.Confirm` ile açık onay alın. Kayıt sonucunu servisten okuyup görünen listeyi yenileyin.

## Seçimden ödemeye

```csharp
var table = tables.First();
var product = menu.First(row => row.CanOrder);
var id = app.Orders.Open(table.Id, new NewItem(product.Id, 2));
var waiting = app.Kitchen.List(OrderStatus.Pending);
app.Kitchen.Start(id);
app.Kitchen.MarkReady(id);
var bill = app.Payments.Bill(id);
app.Payments.Pay(id, PaymentMethod.Cash);
```

Her satır ayrı bir kullanıcı işlemine karşılık gelir. Sepet için kalem kimliğini kullanın. Ödeme sırasında düğmeyi kilitleyin. Yanıt belirsizse `Get(id)` ile durumu tekrar okuyun. Başarıdan sonra masa, mutfak ve panel verilerini yenileyin.

## Gösterim ve hatalar

- `StatusLabel`, `PaymentLabel`, `CreatedAtLocal` ve `ClosedAtLocal` alanları gösterime hazırdır. Tutarları `value.ToString("C2", CultureInfo.GetCultureInfo("tr-TR"))` ile biçimlendirin. Bunun için `System.Globalization` kullanın.
- Doğrulamada `BusinessException.Message` gösterin. Diğer hatalarda kullanıcıya kısa bir Türkçe hata gösterin. İç hata ve bağlantı ayrıntılarını formda görüntülemeyin.
- Eğitim ve uzun sorguları arayüz iş parçacığı dışında çalıştırın. Örneğin `var forecast = await Task.Run(app.Forecasts.ForecastToday);`. Yetersiz geçmişte gösterim verisine kendiliğinden geçmeyin. `SourceLabel`, hedef tarih, MAE ve RMSE değerlerini iki yöntem için gösterin.

## DevExpress geçişi ve ekran sırası

Kurulu Visual Studio sürümü 18.13 ve .NET masaüstü iş yükü doğrulandı. MSBuild değerlendirmesinde `UseLicensedDevExpress` etkinleştirildiğinde `DevExpress.Win 26.1.5` başvurusu oluşur. Varsayılan önizlemede bu başvuru boş kalır. Aynı sürümün ayrı `DevExpress.Win.Design` paketi kurulu bileşenlerin yerel paket dizininde bulundu. UI projesine eklenmedi. Geliştirme hakkı doğrulandıktan sonra önce tek bir küçük ekranı açarak tasarım yüzeyini, araç kutusunu, kaydetme ve yeniden açmayı ve çalışma zamanı görüntüsünü sınayın. Şu aşamada DevExpress denetimiyle tasarımcı testi tamamlanmadı. [Paket açıklaması](https://www.nuget.org/packages/DevExpress.Win/26.1.5) · [Deneme koşulları](../README.md#devexpress-ve-lisans)

Mevcut menüyü, DPI kurallarını, DTO eşlemelerini ve arka planda servis çağrılarını koruyun. Lisanslı geçişte önce menü ekranında `GridControl/GridView`, `TextEdit`, `LookUpEdit`, `SpinEdit`, `SimpleButton` ve `DXErrorProvider` ile liste, form ve doğrulama düzenini sınayın. Ardından diğer ekranlar bu düzeni paylaşabilir. Kontrol Panelinde uygun karşılıklar listeler için `GridControl`, satış çizgisi ve masa halkası için `ChartControl`, ürün çubukları için `RepositoryItemProgressBar`, yüzeyler için `PanelControl` ve gezinme gerekirse `AccordionControl` olur. Türkçe para, eksen, boş durum, odak ve seçili görünümü karşılaştırın.

| Sıra ve ekran | Veri, eylem ve doğrulama | Önerilen denetimler |
| --- | --- | --- |
| 1 · Menü Yönetimi | Kategori ve ürün servislerinden listele, filtrele, oluştur, güncelle, etkinliği değiştir, sil. Kırpılmış ad, yinelenen ad, etkin kategori, kuruş hassasiyeti ve bağlı kayıt engellerini göster. | GridControl, TextEdit, LookUpEdit, SpinEdit, DXErrorProvider |
| 2 · Masa Yönetimi | `ITableService` ile tüm, boş ve dolu masaları listele. Numara ve kapasite düzenle. Dolu masadan etkin siparişe git. Pozitif değer, benzersiz numara ve dolu masa engellerini göster. | GridControl, TileView, SpinEdit |
| 3 · Sipariş Yönetimi | Müsait masa ve satılabilir ürün seç. `IOrderService` ile aç, ekle, adedi değiştir, kaldır ve iptal et. Sipariş toplamını servisten al. Pozitif adet, açık masa ve düzenlenebilir durum doğrulansın. | GridControl, SearchLookUpEdit, SpinEdit |
| 4 · Mutfak Ekranı | `IKitchenService` ile Bekliyor, Hazırlanıyor ve Hazır durumlarını listele. Geçerli sonraki adımı sun. Boş sipariş ve geçersiz geçiş hatasını göster. | TileView, XtraTabControl, SimpleButton |
| 5 · Ödeme ve Hesap | `IPaymentService` ile kalemleri ve toplamı oku. Nakit veya kartı açıkça seçtir, işlemi onayla ve tamamla. Hazır durumunu ve yinelenen ödeme korumasını işle. Sonra masaları ve paneli yenile. | GridControl, RadioGroup, SimpleButton, XtraMessageBox |
| 6 · Yapay Zeka | `ISalesForecastService` ile arka planda tahmin al. Yetersiz geçmişi açıkça bildir. Sentetik gösterimi ayrı kullanıcı seçimine bağla. Veri kaynağı, hedef gün, MAE ve RMSE göster. | PanelControl, LabelControl, GridControl, SimpleButton |

Yinelenen liste ve düzenleme kodunu ortaklaştırmadan önce ikinci gerçek ekranı tamamlayın. İş kuralları ve mutasyonlar servislerde kalır. Kalan ekranlar bu aşamada tasarım eşlemesi düzeyindedir.
