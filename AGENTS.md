# Kodlama ajanları için talimatlar

## Kapsam ve mimari

- [MVP.md](MVP.md) kapsamına uy. Onay almadan kapsamı genişletme.
- Mevcut dört projeli mimariyi koru (`Domain`, `Data`, `Business`, `UI`). İş kurallarını `Business` katmanında tut ve UI formlarına taşıma.
- Nesne yönelimli programlama ilkelerini somut bir ihtiyacı karşılamak için uygula. Gereksiz soyutlamalardan, tasarım kalıplarından ve bağımlılıklardan kaçın.
- Windows Forms ve DevExpress’i başka teknolojilerle değiştirme. Microsoft Access kullanma.
- Önce işlevlerin birlikte çalışmasını sağla, görsel süslemeleri sonra ele al. Sahte yapay zeka özellikleri geliştirme.

## Dil ve görsel kimlik

- Teknik tanımlayıcıları İngilizce yaz. Kod yorumlarını, belgeleri ve kullanıcıya gösterilen metinleri Türkçe yaz.
- Sonraki her arayüz uygulama görevinde yerel `frontend-design` ve `ui-ux-pro-max` becerilerinin `SKILL.md` dosyalarını oku ve uygula.
- Tüm yeni ekranlarda [007E tasarım sistemini](docs/TASARIM_SISTEMI.md) ve sahibin onayladığı [download.svg](docs/download.svg) referansını izle. SVG'deki tutarlar ve kayıtlar yalnızca örnektir. Segoe UI, kalıcı #202020 yan menü, beyaz marka, altta slogan, beyaz simge ve metinli #B91C1C seçili öğe kullan. Ana zemin #F5F5F5, kartlar beyaz, kenarlıklar #E5E5E5, ikincil metin #737373 olmalıdır.
- Dört kompakt göstergeyi, kırmızı ciro vurgusunu, kırmızı satış çizgisini, masa halkasını ve satış adedine orantılı ürün çubuklarını koru. Klavye odağını görünür tut. Durumları Türkçe metinle belirt.

## Yönetim ekranları

- 008A yönetim sayfalarında gerçek veritabanına yazılabilir. Sınamalarda geçici SQLite kullanan `RestaurantServices` örneğini `MainForm` kurucusuna ver. Kullanıcının dosyasında deneme kaydı oluşturma.
- `ManagementPage`, `EditDialog`, `RecordGrid` ve `Feedback` bileşenlerini uygun yerlerde kullan. Doluluğu `TableDto.ActiveOrderId` üzerinden oku. Dolu masada numara ve kapasiteyi düzenlemeye izin ver. Siparişin açılış numarasını koru. Masayı Boşalt eyleminde mevcut siparişi doğrula ve izin verilen iptal için açık onay al. Hazır siparişin kimliğini ödeme ekranına aktar. Masayı geçerli ödeme veya açık iptal onayından sonra boşalt.
- Arayüz değişikliklerinde `tests/UiSmoke.cs` ile `tests/ManagementSmoke.cs` sınamalarını birlikte çalıştır.

## Erişim ve operasyonlar

- Yönetici, Garson ve Aşçı ortak hesaplarını kullan. İş servisleri yetkiyi oturumdan denetler. Mutfak fişlerinde fiyat veya tutar taşıma. Çalışan kaydını ve yönetici onayını ayrı kapsam onayı olmadan açma.
- Rol ve operasyon değişikliklerinde RoleSmoke, OperationsSmoke ve mevcut arayüz sınamalarını yalıtılmış veritabanında çalıştır. Parola, hesap doğrulayıcısı ve gösterim hesap dosyasını depoya ekleme.

## Git ve doğrulama

- Gizli bilgileri, parolaları veya API anahtarlarını asla Git geçmişine ekleme. Açık onay olmadan commit oluşturma veya uzak depoya gönderim yapma.
- DevExpress ikili dosyalarını, kurulum paketlerini ve lisans bilgilerini depoya ekleme. Deneme yalnızca değerlendirme amaçlıdır. Uygulama geliştirmeden veya dosya dağıtmadan önce ilgili kullanım hakkını doğrula.
- Her uygulama görevinin sonunda çözümü derle ve değişiklikle ilgili işlevleri test et. Test etmediğin işlevlerin çalıştığını iddia etme.
- Değiştirilen dosyaları, derleme ve test sonuçlarını, açık sorunları ve riskleri bildir.
