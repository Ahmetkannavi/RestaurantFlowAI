# Geliştirme durumu

Dal `feature/backend-ai-integration`. Temel sürüm `9b2e1b3`. Her satır kendi doğrulamasını kaydeder. Son kaydın kimliği için `git log -1 --oneline` çalıştırın.

| Aşama | Tamamlanan iş ve doğrulama | Sıradaki iş |
| --- | --- | --- |
| A (1804fa5) | Yüklenmeyen kalemlerde sıfır toplam ve geçmişi değiştirme hataları tekrarlandı, düzeltildi. İki geçiş, yinelenen kurulum, veri sınırları, kalıcılık ve Debug derlemesi geçti. | B için menü, masa, sipariş ve istatistik servisleri |
| B1 (ba665f3) | Menü ve masa işlemleri, Türkçe ad denetimi ve etkinlik kuralları tamamlandı. Yalıtılmış SQLite ile 6 test geçti. | Sipariş, mutfak ve ödeme |
| B2 (f968186) | Bekleyen sipariş düzenleme, mutfak, iptal, nakit ve kart kaydı tamamlandı. 11 test geçti. Fiyat yeni satır eklendiğinde sabitlenir. | Kontrol paneli |
| B3 (d575278) | Kontrol paneli, Türkiye gün sınırları, ödeme anı ve yedi günlük ciro doğrulandı. 13 test geçti. | C ile durum değişikliklerini modelde kapsülle |
| C (eeda93f) | Durum ve kapatma kuralları Order içinde kapsüllendi. Arayüzler ve değiştirilebilir saat OOP belgesinde açıklandı. 13 test ve bağımsız SQLite denetimi geçti. | Eşzamanlılık ve hata testleri |
| D (483833e) | 19 xUnit testi geçti. İki eşzamanlı açılış ve ödeme, ikinci satır hatasında geri alma ve eski şemadan yükseltme doğrulandı. | ML.NET tahmin ve testleri |
| E (f4531c4) | ML.NET SDCA, geçici veritabanındaki ödemeler ve ayrı sentetik seriyle sınandı. 22 test geçti. Sentetik MAE 246,00 TL, RMSE 309,12 TL. | UI sözleşmelerini ve kurulumu belgele |
| F (5abf4a0) | Başlatma, Türkçe etiketler ve ekran eşlemesi hazır. Debug derlemesi ve 22 test geçti. Mevcut WinForms başlangıcı korundu. | Bağımsız bulguları ve kalite denetimini tamamla |
| G (f15fdb1) | Bağımsız inceleme ve denetim bulguları giderildi. Ürün ve masa etiketi geçişi eklendi. Debug ve Release ayrı ayrı 25/25 geçti. SQLite denetimi ve geçiş uyumu başarılı. | Belgeleri ve teslim doğrulamasını tamamla |
| H (0c1d9ec) | README, MVP ve dokuz teknik belge güncellendi. Yerel bağlantılar, kod blokları ve Git farkı kontrol edildi. | DevExpress çalışma zamanını doğrula |
| 007A | DevExpress.Win 26.1.5, üç yerel geçiş ve yedi tetikleyici doğrulandı. Debug ve Release açıldı, her birinde 25/25 test geçti. Modern Red Hospitality belgelendi. | Uygun geliştirme lisansını ve tasarımcı desteğini doğrula |

007A denetimi tamamlandı ve geliştirme dalına gönderim onaylandı. Mevcut yerel veritabanı salt okunur incelendi. Deneme bitişi 18 Ocak 2027. Uygulama geliştirme hakkı henüz doğrulanmadı. Deneme dosyalarının yeniden dağıtımı yasaktır. [Lisans koşulları](../README.md#devexpress-ve-lisans)

## 007B · Masaüstü önizlemesi

Başlangıç kaydı `d5463b1`. Birleştirme ve gönderim için ayrı onay gerekiyor.

| Aşama | Tamamlanan iş ve doğrulama |
| --- | --- |
| A · İlk denetim | Dal temizdi. Belgeler, UI, servis sözleşmeleri ve SQLite kurulumu incelendi. 26.1.5 geri yüklemesi, Debug derlemesi ve başlangıç denemesi geçti. Üç geçiş ve yedi tetikleyici doğrulandı. |
| B · Tasarım sistemi | UI içinde `Theme.cs`, `Symbols.cs` ve `Controls.cs` ile palet, tipografi, simgeler ve etkileşimler tanımlandı. |
| C · Ana pencere | `MainForm`, tasarımcı dosyası, `Program.cs`, `Shell.cs` ve UI projesi güncellendi. Özgün `RestaurantFlowAI.ico`, tek pencerede yedi hedef ve klavye geçişleri hazırlandı. |
| D · Kontrol paneli | `Dashboard.cs` ve `Charts.cs` tek servis sonucunu gösteriyor. `RestaurantServices.cs` ve `RestaurantDbContext.cs` salt okunur açılış sağlıyor. |
| E · Kullanıcı etkileşimleri | F5, Alt+1…7, yükleme, son güncelleme, hata, boş durum, tablo ve alan bileşenleri hazır. |
| F · Masaüstü | Gerçek pencerede navigasyon, yenileme ve boyutlar incelendi. Asgari yükseklik, dar tablo başlıkları, grafik etiketleri ve odak düzeltildi. |
| G · Sınama ve inceleme | Debug ve Release derlemeleri uyarısız geçti. Her ikisinde 25/25 test başarılı. SQLite denetimi, model uyumu ve yeni `tests/UiSmoke.cs` geçti. Kullanıcı veritabanının özeti değişmedi. |
| H · Teslim | README, MVP, mimari, veritabanı ve entegrasyon belgeleri güncellendi. [Tasarım sistemi](TASARIM_SISTEMI.md) ve [UI sınama raporu](UI_TEST_RAPORU.md) eklendi. Beş görüntü yerel `artifacts/007B/preview/` klasöründe. |

**007B teslimindeki durum** — Kontrol Paneli görsel onaya sunuldu. Önizleme standart Windows Forms kullanıyordu. Kalan altı ekranın işlevleri bu sürüme bağlanmadı.

## 007C · Onaylanan önizlemenin iyileştirilmesi

Sahip 007B görsel temelini onayladı. Seçili menü işareti, klavye odağı, kart ölçüleri, TL ekseni ve dar pencere listeleri iyileştirildi. `Charts.cs`, `Controls.cs` ve `Dashboard.cs` güncellendi. Dört UI belgesinde sonuçlar ve sonraki altı ekranın servis ve denetim eşlemesi kaydedildi. Debug ve Release 25/25, SQLite ve arayüz sınamaları başarılı. [Görsel sınamalar](UI_TEST_RAPORU.md#007c-doğrulaması)

Menü Yönetimi Release yapılandırmasında `DevExpress.Win.Grid 26.1.5` ile GridControl ve GridView kullanır. Yerel `DevExpress.Win.Design 26.1.5` paketi ve Visual Studio masaüstü iş yükü mevcut. DevExpress tasarımcısı ve diğer ekranların geçişi ayrıca bekliyor.

## 007E · Görsel tasarım onaylandı

[Onaylı SVG](download.svg) temelinde antrasit menü, kırmızı seçim, dört gösterge, satış çizgisi, masa halkası ve satış adedine orantılı ürün çubukları uygulandı. [Tasarım sistemi](TASARIM_SISTEMI.md) ve [sınama sonuçları](UI_TEST_RAPORU.md) güncellendi. Menü Yönetimi grid geçişi doğrulandı, kalan ekranlarda standart önizleme korunuyor.

## 008A · Yönetim ekranları

007E kontrol noktası `9045e4c` geliştirme dalına gönderildi. Menü ve Masa Yönetimi mevcut servislerle bütünleştirildi. Tasarım, şema ve sipariş kuralları korundu. [Yönetim sınamaları](UI_TEST_RAPORU.md) ve görsel onay sonrasında ayrı kayıtlar planlanıyor. 008B henüz başlatılmadı.

## 008B · Yerel restoran operasyonları

008A ve onaylı antrasit arayüz sırasıyla `0473739` ve `1591acb` ile geliştirme dalına gönderildi. Ardından üç sabit rol, sipariş girişi, fiyat içermeyen mutfak görünümü ve yerel ödeme tamamlandı. Ticari personel kayıt ve onay akışı ertelendi. 008B değişiklikleri yerel incelemeye açıktır.
