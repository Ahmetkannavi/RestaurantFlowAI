# RestaurantFlow AI — Akademik MVP

**Resmî proje adı** — Yapay Zeka Destekli Entegre Restoran ve Kafe Yönetim Sistemi

## Mevcut durum

Dört üretim projesi, SQLite ve EF Core geçişleri, iş servisleri, yerel ML.NET tahmini ve otomatik testler hazır. Siparişten ödeme ve masa boşaltmaya kadar akış servisler üzerinden sınandı. DevExpress WinForms deneme kurulumu ve çalışma zamanı uyumluluğu doğrulandı. Release yapılandırmasında Menü Yönetimi gerçek `GridControl` ve `GridView` ile çalışır. Windows Forms önizlemesinde [Kontrol Paneli](docs/UI_TEST_RAPORU.md) gerçek kayıtları salt okunur gösterir. Menü ve Masa Yönetimi ekranları servisler üzerinden kayıt ekler, günceller, etkinlik durumunu değiştirir ve izin verilen kayıtları siler. Sipariş, mutfak ve yerel ödeme ekranları ortak veritabanına bağlıdır. İş akışı üç sabit rol hesabıyla çalışır. Yapay Zeka ekranı yöneticiye iki ayrı veri kaynağıyla günlük ciro tahmini sunar. Lisanslı DevExpress dağıtım sınırları devam eder.

## Teknoloji yığını

- C# ve .NET 10, Visual Studio 2026, Windows Forms
- DevExpress WinForms (zorunlu, UI projesinde koşullu `DevExpress.Win 26.1.5` başvurusu, [deneme koşulları](README.md#devexpress-ve-lisans))
- SQLite ve Entity Framework Core
- ML.NET 5.0.1 (yerel SDCA regresyonu)
- Git ve GitHub

## Onaylı görsel kimlik

[Modern Red Hospitality](docs/TASARIM_SISTEMI.md), [007E referansı](docs/download.svg) ve Segoe UI önizlemede uygulanır. Hedef dağılım yaklaşık %60 beyaz ve açık nötr yüzeyler, %30 antrasit ve gri, %10 mat kırmızı vurgudur.

| Kullanım | Renk |
| --- | --- |
| Ana zemin ve beyaz kartlar | `#F5F5F5`, `#FFFFFF` |
| Antrasit ve ikincil metin | `#202020`, `#737373` |
| Kenarlıklar | `#E5E5E5` |
| Mat kırmızı vurgu | `#B91C1C` |

Kırmızı küçük vurgu alanlarıyla sınırlıdır. Geniş kırmızı zeminlerden, aşırı doygunluktan, sert renk geçişlerinden ve yorucu efektlerden kaçınılır. Durum renkleri ölçülü kullanılır ve erişilebilir Türkçe metinlerle desteklenir.

## Servisleri hazır olan modüller

| Modül | Kapsam |
| --- | --- |
| Menü Yönetimi | Kategori ve ürün oluşturma, listeleme, güncelleme ve silme. Ürün fiyatlarını yönetme ve girdileri doğrulama. |
| Masa Yönetimi | Masaları, müsaitlik durumlarını ve aktif siparişlerini listeleme. |
| Sipariş Yönetimi | Sipariş oluşturma, ürün ve adet girme, toplam tutarı hesaplama ve siparişi veritabanına kaydetme. |
| Mutfak Ekranı | Siparişleri görüntüleme ve durumlarını Bekliyor, Hazırlanıyor veya Hazır olarak güncelleme. |
| Ödeme ve Hesap | Hesap ayrıntılarını görüntüleme, ödemeyi tamamlama, siparişi kapatma ve masayı müsait duruma getirme. |
| Kontrol Paneli | Gerçek veritabanı kayıtlarından temel istatistikler üretme. |
| Yapay Zeka | Ödenen siparişlerden günlük ciro tahmini, kronolojik değerlendirme, haftalık kıyas ve ayrı sentetik gösterim. |

**Temel iş akışı** — Masa seçimi → Sipariş oluşturma → Mutfak → Sipariş hazır → Ödeme → Masanın boşaltılması

## Kapsam dışı

- Çalışan kaydı, yönetici onayı, kişi bazında hesap yönetimi ve gelişmiş yetkilendirme. Akademik gösterimde üç ortak rol hesabı kullanılır.
- Stok yönetimi, reçeteler ve malzemeler
- Maliyet ve kâr yönetimi
- Gelişmiş raporlama ve ticari çok şubeli kullanım özellikleri

## Nihai uygulama için kabul ölçütleri

- Sipariş iş akışı masa seçiminden masanın tekrar müsait olmasına kadar uçtan uca çalışır.
- İlişkisel veriler kalıcı olarak saklanır ve kapsamda belirtilen oluşturma, okuma, güncelleme ve silme (CRUD) işlemleri çalışır.
- Girdiler doğrulanır ve hatalar anlamlı Türkçe mesajlarla açıklanır.
- Nesne yönelimli programlama ilkeleri kodda görülebilir.
- Arayüz DevExpress WinForms tabanlıdır ve gerçek bir yerel makine öğrenmesi özelliği uygulamaya entegre edilmiştir.
- Çözüm başarıyla derlenir ve işlevsel testler geçer.
- Belgeler ve kullanıcı arayüzü Türkçedir.
