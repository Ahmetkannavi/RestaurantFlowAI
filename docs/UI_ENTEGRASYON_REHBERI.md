# Windows Forms entegrasyonu

Aşağıdaki örnekler gelecekteki DevExpress ekranları içindir. Mevcut açılış boş `MainForm` gösterir. `DevExpress.Win 26.1.5` çalışma zamanı doğrulandı. Görsel tasarımcı desteği ayrıca sınanmalıdır. [Deneme lisansı ve kullanım koşulları](../README.md#devexpress-ve-lisans)

## Modern Red Hospitality

Sonraki her UI uygulama görevinde yerel `frontend-design` ve `ui-ux-pro-max` becerilerini okuyup uygulayın. Yazı tipi Segoe UI'dır.

| Yaklaşık pay | Kullanım |
| --- | --- |
| %60 | Genel zemin `#FAFAFA`, beyaz içerik yüzeyleri `#FFFFFF`, açık gri bölümler `#F5F5F5` |
| %30 | Antrasit `#202020`, ikincil metin `#737373`, kenarlıklar `#E5E5E5` |
| %10 | Birincil eylem ve seçili öğe gibi küçük vurgularda mat kırmızı `#B91C1C` |

Kırmızıyı geniş arka planlara yaymayın. Aşırı doygun renklerden, sert geçişlerden ve yorucu efektlerden kaçının. Durum renklerini seyrek kullanın. Örneğin masada “Dolu” veya “Müsait” metni de görünsün. İkincil metni beyaz yüzeyde kullanın ve her durumun kontrastını kontrol edin.

## Başlangıç ve yaşam süresi

Uygulama açılırken bir kez `RestaurantServices` oluşturup `InitializeDatabase()` çağırın. Servis örneğini saklayın ve ekranlara yalnızca ihtiyaç duydukları arayüzleri verin. Her işlem kendi kısa ömürlü bağlamını açıp kapatır.

```csharp
using RestaurantFlowAI.Business;
using RestaurantFlowAI.Domain;

var app = new RestaurantServices();
app.InitializeDatabase();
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
