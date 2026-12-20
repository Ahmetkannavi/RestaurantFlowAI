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
- [Modern Red Hospitality](docs/UI_ENTEGRASYON_REHBERI.md#modern-red-hospitality) kimliğini ve Segoe UI yazı tipini kullan. Yaklaşık %60 açık yüzey, %30 antrasit ve gri, %10 mat kırmızı vurgu hedefle. Durumları erişilebilir Türkçe metinlerle belirt.

## Git ve doğrulama

- Gizli bilgileri, parolaları veya API anahtarlarını asla Git geçmişine ekleme. Açık onay olmadan commit oluşturma veya uzak depoya gönderim yapma.
- DevExpress ikili dosyalarını, kurulum paketlerini ve lisans bilgilerini depoya ekleme. Deneme yalnızca değerlendirme amaçlıdır. Uygulama geliştirmeden veya dosya dağıtmadan önce ilgili kullanım hakkını doğrula.
- Her uygulama görevinin sonunda çözümü derle ve değişiklikle ilgili işlevleri test et. Test etmediğin işlevlerin çalıştığını iddia etme.
- Değiştirilen dosyaları, derleme ve test sonuçlarını, açık sorunları ve riskleri bildir.
