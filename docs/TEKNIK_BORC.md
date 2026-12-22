# Teknik borç ve denetim

Tek işletme, tek Windows bilgisayarı ve eşzamanlı birkaç yerel işlem varsayıldı. İşletme kayıtları ile tanıtım tahmini ayrı tutuldu. Denetim sonunda açık kritik veya yüksek öncelikli bulgu kalmadı.

| Öncelik | Somut bulgu ve sonuç | Düzeltme |
| --- | --- | --- |
| Yüksek | Kalemler istenmeden okunan siparişin toplamı sıfır görünebiliyordu. | EF Core otomatik yükleme ve bağımsız SQLite testi. |
| Yüksek | Silme engellense bile kapalı hesap güncellenebiliyor veya kalem eklenebiliyordu. | İkinci geçişte yazma tetikleyicileri, modelde kapalı durum koruması. |
| Yüksek | Menü adı değişikliği mutfaktaki siparişi başka adla gösterebiliyordu. | Üçüncü geçiş, sipariş anındaki ürün adı ve masa numarası, eski şema yükseltme testi. |
| Orta | Kilit bekleyen açılışın zamanı önceki kapanışın önüne geçebiliyordu. | Saat, yazma işlemi içinde masa uygunluğu doğrulandıktan sonra okunur. |
| Orta | Birden fazla uç fiyat ve adet, ondalık toplamın kuruş duyarlılığını aşabiliyordu. | Sipariş tutarı sınırı ve kuruş bazlı toplama. Sınırın bir kuruş üzeri de sınandı. |
| Düşük | Boş kalem başvuruları ve değerlendirme satırı sayısının anlamı belirsizdi. | Türkçe doğrulama, ayrı değerlendirme ve son eğitim sayıları. |

## Kalan sınırlamalar

- Geçiş öncesinde değişmiş ad veya masa numarasının özgün değeri eski şemada yoktur. Yükseltme anındaki değer korunur.
- Menü araması Türkçe karşılaştırma için adayları belleğe alır. Geçmiş listesi sayfasızdır. Büyük işletme verisiyle gecikme ölçülürse sayfalama ve veritabanı tarafında Türkçe arama değerlendirilmelidir.
- Panel tutarlı okuma için kısa bir işlem açar. Yoğun eşzamanlı kullanım için yük testi yapılmadı. Her mutasyon tek işlemde korunur. Birden çok ekranda eski veriye dayanarak yapılan iki geçerli adet değişikliğinde son kayıt geçerlidir.
- SQLite şema yenilemelerinde özel tetikleyicileri ayrıca doğrulayın. İş akışının tüm adımları servis ve model üzerinden uygulanır. Elle SQL yazan bir istemci tüm geçiş kurallarını devralmaz.
- Model her çağrıda yeniden eğitilir. Gerçek veride hata karşılaştırması ve görsel ekran testleri sonraki aşamalardadır.

`ponytail-debt` taramasında işaretli erteleme sayısı 0, yükseltme koşulu eksik işaret sayısı 0.

## 008A · Açık konular

- **Teslim sınırlaması** — DevExpress.Win, DevExpress.Win.Grid ve Win.Design 26.1.5 yerelde var. Menü Yönetimi Release derlemesinde gerçek GridControl/GridView kullanır. Değerlendirme lisansı yeniden dağıtıma izin vermiyor ve geçerli ticari veya akademik teslim hakkı ayrıca doğrulanmalı.
- **Orta** — Menü filtreleri yüklü listeyi tarar, her masa için bir denetim oluşturulur. Çok büyük salonlar ve uzun süreli bellek kullanımı ölçülmedi. Dışarıdan yapılan değişiklikler F5 veya sayfaya dönüşle yüklenir.
- **Düşük** — Uzun adlar tabloda kısalabilir. Tam ad düzenleme penceresindedir. Dar pencere masa kartlarını dikey kaydırır. İkinci fiziksel monitör ve ekran okuyucu sınanmadı.
- **Ticari kapsam** — Kişi bazında hesaplar, çalışan kaydı, yönetici onayı ve işlem sahipliği ertelendi. Yerel rol hesapları Windows profilinin dosya erişimine dayanır.
- **İlave sipariş** — Hazırlık başladıktan sonra mevcut siparişe kalem eklenmez. Ayrı mutfak partileri yeni tasarım gerektirir.
