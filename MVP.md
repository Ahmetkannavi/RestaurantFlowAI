# RestaurantFlow AI — Akademik MVP

**Resmî proje adı** — Yapay Zeka Destekli Entegre Restoran ve Kafe Yönetim Sistemi

## Mevcut durum

`Domain`, `Data`, `Business` ve `UI` projelerini içeren .NET 10 çözümü ve boş Windows Forms ana penceresi hazır. Beş alan modeli, SQLite şeması, ilk EF Core geçişi ve tanıtım verileri mevcut. Aşağıdaki modüllerin iş akışları ve ekranları planlama aşamasında.

## Teknoloji yığını

- C# ve .NET 10, Visual Studio 2026, Windows Forms
- DevExpress WinForms (zorunlu, kurulumu geçici olarak ertelendi)
- SQLite ve Entity Framework Core
- ML.NET (uygulanabilirliğe bağlı olarak planlanıyor)
- Git ve GitHub

## Planlanan modüller

| Modül | Kapsam |
| --- | --- |
| Menü Yönetimi | Kategori ve ürün oluşturma, listeleme, güncelleme ve silme. Ürün fiyatlarını yönetme ve girdileri doğrulama. |
| Masa Yönetimi | Masaları, müsaitlik durumlarını ve aktif siparişlerini listeleme. |
| Sipariş Yönetimi | Sipariş oluşturma, ürün ve adet girme, toplam tutarı hesaplama ve siparişi veritabanına kaydetme. |
| Mutfak Ekranı | Siparişleri görüntüleme ve durumlarını Bekliyor, Hazırlanıyor veya Hazır olarak güncelleme. |
| Ödeme ve Hesap | Hesap ayrıntılarını görüntüleme, ödemeyi tamamlama, siparişi kapatma ve masayı müsait duruma getirme. |
| Kontrol Paneli | Gerçek veritabanı kayıtlarından temel istatistikler üretme. |
| Yapay Zeka | Yerel olarak çalışan bir gerçek makine öğrenmesi özelliği. Öncelikli seçenek, uygulanabilirliği doğrulanırsa ML.NET ile satış tahmini. |

**Temel iş akışı** — Masa seçimi → Sipariş oluşturma → Mutfak → Sipariş hazır → Ödeme → Masanın boşaltılması

## Kapsam dışı

- Kimlik doğrulama ve gelişmiş kullanıcı rolleri
- Stok yönetimi, reçeteler ve malzemeler
- Maliyet ve kâr yönetimi
- Gelişmiş raporlama ve ticari çok şubeli kullanım özellikleri

## Kabul ölçütleri

- Sipariş iş akışı masa seçiminden masanın tekrar müsait olmasına kadar uçtan uca çalışır.
- İlişkisel veriler kalıcı olarak saklanır ve kapsamda belirtilen oluşturma, okuma, güncelleme ve silme (CRUD) işlemleri çalışır.
- Girdiler doğrulanır ve hatalar anlamlı Türkçe mesajlarla açıklanır.
- Nesne yönelimli programlama ilkeleri kodda görülebilir.
- Arayüz DevExpress WinForms tabanlıdır ve gerçek bir yerel makine öğrenmesi özelliği uygulamaya entegre edilmiştir.
- Çözüm başarıyla derlenir ve işlevsel testler geçer.
- Belgeler ve kullanıcı arayüzü Türkçedir.
