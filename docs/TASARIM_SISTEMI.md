# Modern Red Hospitality · 007E

[Proje sahibinin onayladığı SVG](download.svg) tüm işlevsel ekranlar için görsel kaynaktır. Görseldeki sayılar, ürünler ve tarihler örnektir. Ekranlar kendi servislerinden veri alır. Yeni ekranlarda önce yerel `frontend-design` ve `ui-ux-pro-max` talimatlarını okuyun.

![Onaylı yerleşim](download.svg)

## Giriş türü seçimi · Minimal Corporate Hospitality

Giriş alanının zemini #202020, ikincil yüzeyleri #303030, kenarlıkları #484848 ve yardımcı metni #A3A3A3 rengindedir. Mevcut kırmızı servis amblemi sol üsttedir. Segoe UI kullanılır. Ekranın ortasında 396 mantıksal piksele kadar genişleyen bir grup vardır. Kırmızı yönetici düğmesi 54, eş boyutlu çalışan düğmeleri 48 mantıksal piksel yüksekliğindedir. Kullanıcı adı, maskeli parola, Giriş Yap ve Geri Dön denetimleri aynı düzeni paylaşır.

## Pencere ve ortak kurallar

- `Theme` ve `Symbols` ortak renk, yazı ve simgeleri tanımlar. Segoe UI kullanın. Açıklamalar 13, gövde 15, bölüm başlığı 17 kalın, sayfa başlığı 32 kalın ve sayılar en çok 34 mantıksal pikseldir.
- `Sidebar` kalıcı #202020 zemindedir. 800 birimlik referansta 155 birimdir. Uygulamada genişlik 210–288 mantıksal birimle sınırlıdır. Kırmızı servis kapağı amblemi, beyaz RestaurantFlow, açık gri “AI • Yönetim Sistemi” ve altta iki satırlık slogan korunur.
- Yedi bölüm aynı aralıkla yerleşir. Seçili öğe tamamen #B91C1C, metin ve simge beyazdır. Diğerleri açık gri, klavye odağı beyaz çerçevedir. `Alt+1` ile `Alt+7` menü sırasını izler.
- `PageHeader` solda başlık ve altında Türkiye tarihini gösterir. Sağda kırmızı Yenile düğmesi bulunur. Son güncelleme saati düğmenin erişilebilir açıklamasındadır.
- Ana zemin #F5F5F5, kart #FFFFFF, kenarlık #E5E5E5, metin #202020 ve ikincil metin #737373. Kart arası 12–16, dış pay 16–24 birimdir. Ağır gölgeler ve büyük koyu özet kartları kullanmayın.

## Kontrol Paneli

`MainForm` tek bir menü, başlık, panel ve ileti alanı tutar. 1366×768 başlangıç ve 1000×600 alt sınır 96 DPI içindir. Dar alanda kullanılabilir yüksekliğe göre önce grafik satırı küçülür. Gerektiğinde panel dikey kayar.

1. `Metric` kartları aynı hizada ve eşit yükseklikte, hedef panel yüksekliğinin %18'idir. Günlük Ciro üst çizgisi ve değeri kırmızı, Ödenen Sipariş, Aktif Sipariş ve Ortalama Tutar değerleri antrasittir. Tutarlar kuruş dahil gösterilir.
2. Grafikler yaklaşık %41 yükseklik ve 65/35 genişlik paylaşır. `SalesChart` kırmızı çizgi, açık kırmızı alan, Türkçe tarihler ve TL ekseni kullanır. Fare veya odakta ok tuşlarıyla günlük tutar okunur. `TableSummary` merkezde toplamı, kırmızıyla dolu ve açık griyle boş masaları gösterir. Her iki sayı da yazıyla etiketlenir.
3. Alt satır aynı sütunları izler. `ListSection` ve `RecordGrid` salt okunur. Son Siparişler tablosunda masa, metinle desteklenen durum ve sağa hizalı tutar bulunur. Kart genişliği 620 birime ulaşınca açılış zamanı görünür. Çok Satan Ürünler listesinde her kırmızı çubuğun uzunluğu satış adedinin ilk sıradaki adede oranıdır. Günlük listeyi servis azalan sırayla verir. Veri yoksa ayrı açıklamalar gösterilir.

## Etkileşim ve sonraki ekranlar

`ActionButton` en az 44 birim yüksekliğinde olmalıdır. Ana eylem dolgulu, ikincil eylem çerçeveli, yıkıcı eylem açık bir fiil ve kırmızı yazıyla gösterilir. Üzerine gelme, klavye odağı ve işlem sırasında devre dışı kalma farklı görünür. Tab sırası ekrandaki sırayı izler. Odak çerçevesi 2 birimdir.

`Yenile` veya F5 tek sorgu başlatır. Okuma bitince son güncelleme saati erişilebilir açıklamaya yazılır. Boş veri, bekleme ve hata ayrı gösterilir. Hata sonrasında eski tutarlar güncelmiş gibi sunulmaz. Teknik ayrıntılar `Trace` kanalına gider. Ödeme ve ciro hesapları formlara taşınmaz.

008A yönetim ekranında ana eylem sağ üstte, düzenleme, etkinlik ve silme seçili kayda bağlı olarak alttadır. `MenuPage` içinde sekmeler, görünür arama ipucu ve durum süzgeci bulunur. `TablePage` kartları metin, simge ve renkle doluluğu, kırmızı çerçeveyle seçimi gösterir. İletişim kutularında Kaydet ve Vazgeç aynı yerde kalır. İlgili servisler [entegrasyon rehberindedir](UI_ENTEGRASYON_REHBERI.md).

## İnceleme listesi

- [ ] Tab, Shift+Tab, Enter ve sayfa kısayollarıyla eylemlere erişiliyor.
- [ ] Dar pencerede başlıklar okunuyor, tüm bölümlere kaydırılabiliyor.
- [ ] Sıfır, uzun tutar, Türkçe karakter, yükleme, hata ve yeniden deneme ayrı denendi.
- [ ] Yeni özellikler gerçek servislerden veri alıyor ve veritabanı dışında yürütülmesi gereken denemeler yalıtıldı.
- [ ] Derleme, UI sınaması ve lisans kontrolü kaydedildi.

Debug önizlemesi standart Windows Forms kullanır. Release yapılandırmasında Menü Yönetimi DevExpress GridControl ve GridView kullanır. Dağıtım öncesinde [lisans koşullarının](../README.md#devexpress-ve-lisans) sağlandığı doğrulanmalıdır.
