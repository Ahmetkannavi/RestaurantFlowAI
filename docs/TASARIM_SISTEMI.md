# Modern Red Hospitality

Restoran çalışanı önce bugünkü ciroyu ve masaları, sonra ilgili siparişleri okumalıdır. Önizleme, bu sırayı tek bir Windows Forms penceresinde korur. Yeni ekranlarda önce `frontend-design` ve `ui-ux-pro-max` talimatlarını okuyun. Renk ve yazı tipi seçimlerinde [onaylı kimliği](../MVP.md) koruyun.

## Görsel kurallar

`Theme.cs` ortak değerleri, `Symbols.cs` aynı 24 birimlik ızgarada çizilen simgeleri tanımlar. Servis kapağı amblemi ve uygulama simgesi projeye özgüdür.

| Öğe | Kullanım |
| --- | --- |
| Açık yüzeyler, yaklaşık %60 | `#FAFAFA` zemin, `#FFFFFF` kart, `#F5F5F5` sütun başlığı ve simge zemini |
| Koyu ve nötr öğeler, yaklaşık %30 | `#202020` menü ve ana metin, beyaz üstünde `#737373` ikincil metin, `#E5E5E5` ayraç |
| Vurgu, yaklaşık %10 | `#B91C1C` birincil düğme, etkin sayfa, grafik ve küçük simgeler |
| Segoe UI | Açıklama 13, gövde 15, bölüm 17 kalın, sayfa 28 kalın, sayı 30–38 kalın. Büyük tutarda yazı küçülür. |
| Yerleşim | 96 DPI tabanında 4, 8, 12, 16, 24, 32 birim. Kart arası 16, dar alanda 12, dış pay 24 veya 32. Kart kenarı 1, köşe 12 birim. |

Büyük kırmızı zemin, yoğun gölge, gradyan ve gereksiz hareket kullanmayın. Durumu kelimeler ve sayılarla da gösterin. Normal metinde en az 4,5:1 karşıtlık hedefleyin.

## Pencere ve panel

- `MainForm` tek `Sidebar`, `PageHeader`, `Dashboard` ve `MessagePanel` tutar. Sayfa değişimi form üretmez. `Alt+1` ile `Alt+7` arasındaki kısayollar menü sırasını izler. Seçili sayfa beyaz yüzey, kalın yazı ve erişilebilir açıklama alır.
- İlk boyut 1366×768, alt sınır 1000×600 mantıksal birimdir. `PerMonitorV2` ölçeği uygulanır. Altı göstergeyi güncel tutan tek kaynak `DashboardDto` olur. Panel genişliği 960 birimin altındaysa kartlar iki sıraya, listeler alt alta geçer. Gerekince dikey kaydırma açılır.
- `SalesChart` yedi günün tutarlarını, `TableSummary` boş ve dolu masa sayılarını gösterir. Grafik odaktayken sağ ve sol oklar gün seçer. Üzerine gelince de gün ve tutar okunabilir. Dolu masa rengi tek başına bilgi taşımaz.
- `RecordGrid` salt okunur, son sütunu sağa hizalıdır. Sipariş durumu için `StatusLabel`, Türkiye saati için `CreatedAtLocal` kullanılır. Tutarlar `Theme.Money` ile kuruş dahil gösterilir. Taşan değerler için tam metni erişilebilir ad veya hücre ipucunda koruyun.

## Etkileşim ve sonraki ekranlar

`ActionButton` en az 44 birim yüksekliğinde olmalıdır. Ana eylem dolgulu, ikincil eylem çerçeveli, yıkıcı eylem açık bir fiil ve kırmızı yazıyla gösterilir. Üzerine gelme, klavye odağı ve işlem sırasında devre dışı kalma farklı görünür. Tab sırası ekrandaki sırayı izler. Odak çerçevesi 2 birimdir.

`Yenile` veya F5 tek sorgu başlatır. Okuma bitince son güncelleme saati görünür. Boş veri, bekleme ve hata ayrı gösterilir. Hata sonrasında eski tutarlar güncelmiş gibi sunulmaz. Teknik ayrıntılar `Trace` kanalına gider. Ödeme ve ciro hesapları formlara taşınmaz.

Örneğin Menü Yönetimi onaylandığında arama kutusunu görünür bir etiketle `Feedback.Field("Ürün adı", search: true)` üzerinden oluşturun. `IProductService.List` sonucunu tabloya verin. Hatalı alanda `Feedback.ValidateField`, silmeden önce `Feedback.Confirm` kullanın. Başarıyı yalnızca servis doğruladıktan sonra bildirin. Yeni sayfayı tek kez oluşturun veya değiştirirken abonelik ve kaynaklarını kapatın. Diğer sözleşmeler [entegrasyon rehberindedir](UI_ENTEGRASYON_REHBERI.md).

## 007C iyileştirmeleri

- Seçili menü öğesi beyaz zemin ve 3 birimlik mat kırmızı sol işaret kullanır. Odak ayrı bir antrasit çerçeveyle görünür. Simge ve metin başlangıçları menü boyunca ortaktır.
- Gösterge kartları geniş düzende 100, dar düzende 84 birimdir. Tüm kartlarda değer, simge ve ilk etiket satırı aynı hizada başlar. Değer yazısı, tutarın kendisi korunarak kullanılabilir alana göre küçülür.
- Satış grafiğinde TL ekseni okunabilir adımlar, büyük değerlerde bin, mn ve mlr birimleri kullanır. Dar tarihler sayısal biçime döner. Günün tam tutarı fare veya klavye seçimiyle üstte gösterilir. Satışsız görünümde sıfır çizgisi ve açıklama bulunur.
- Dar düzende altı kart iki sırada, listeler alt alta görünür. Son beş satır için liste yüksekliği içeriğe göre ayarlanır. Ana içerik gerektiğinde tek panelde kaydırılır. Etkin olmayan listeler varsayılan satırı koyu seçili göstermez.

## İnceleme listesi

- [ ] Tab, Shift+Tab, Enter ve sayfa kısayollarıyla eylemlere erişiliyor.
- [ ] Dar pencerede başlıklar okunuyor, tüm bölümlere kaydırılabiliyor.
- [ ] Sıfır, uzun tutar, Türkçe karakter, yükleme, hata ve yeniden deneme ayrı denendi.
- [ ] Yeni özellikler gerçek servislerden veri alıyor ve veritabanı dışında yürütülmesi gereken denemeler yalıtıldı.
- [ ] Derleme, UI sınaması ve lisans kontrolü kaydedildi.

Önizleme standart Windows Forms kullanır. DevExpress ile uygulama geliştirmek için [lisans koşullarının](../README.md#devexpress-ve-lisans) sağlandığı doğrulanmalıdır.
