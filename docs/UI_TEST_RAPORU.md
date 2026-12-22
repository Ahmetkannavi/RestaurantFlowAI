# Masaüstü sınama raporu

## 007B önizlemesi

20 Aralık 2026 · Windows x64 · .NET SDK 10.0.401 · .NET 10.0.16. Kapsam tek bilgisayarda çalışan, salt okunur Windows Forms önizlemesidir.

## Derleme ve otomatik kontroller

| Denetim | Sonuç |
| --- | --- |
| Debug ve Release | İki derlemede de 0 hata, 0 uyarı |
| xUnit | Her iki yapılandırmada aynı 25 test geçti. Atlanan veya başarısız test yok. |
| `tests/DatabaseSmoke.cs` | Geçişler, kalıcılık, tanıtım verisi, kuruş hesabı ve kısıtlar geçti. EF Core bekleyen model değişikliği bildirmedi. |
| `tests/UiSmoke.cs` | Boş veritabanı, altı geçici sayfa, çift yenileme, okuma sırasında sayfa geçişi, listeler, iş ve teknik hata ayrımı, yeniden deneme, yerleşim ve kapanış geçti. |
| Çıktı taraması | Debug önizlemesinde DevExpress dosyası yok. DevExpress etkin Release çıktısı yerel değerlendirme DLL’lerini içerir ve dağıtım için kullanılmaz. |

Arayüz denetimi geçici SQLite dosyasında gerçek servislerle bir ödeme ve açık sipariş oluşturur. 3 × 19,95 TL için ciro 59,85 TL, etkin sipariş sayısı 1 olarak doğrulandı. Bu test dosyası kapanışta silinir. Özel sınamalar 25 xUnit örneğinden ayrıdır.

```powershell
dotnet build RestaurantFlowAI.sln -c Debug
dotnet test RestaurantFlowAI.sln -c Debug --no-build
dotnet build RestaurantFlowAI.sln -c Release
dotnet test RestaurantFlowAI.sln -c Release --no-build
dotnet run --file tests/DatabaseSmoke.cs
dotnet run --file tests/UiSmoke.cs
dotnet run --file tests/UiSmoke.cs -- --96dpi
```

## Görsel inceleme

Gerçek Debug ve Release uygulamaları açıldı. Menü, Alt+1, Alt+5, Alt+7, geri dönüş, Tab, F5, Yenile, grafik, büyütme, normal boyuta dönüş, daraltma, kaydırma ve kapanış denendi. Son güncelleme saati değişti. Türkçe metinler, ₺0,00, üç boş masa, yedi sıfır satış noktası ve iki boş liste incelendi.

| Ortam | Gözlem |
| --- | --- |
| Gerçek ekran 1920×1080, %125, 120 DPI | Normal ve büyütülmüş görünümde altı kart yan yana. Daraltıldığında iki satır, listeler alt alta ve erişilebilir dikey kaydırma. |
| Otomatik form, 120 DPI | 1246×738 alt sınırı, 1366×768 ve 1920×1080 pencere boyutları sınandı. Dar boyutta dikey kaydırma var. |
| 96 DPI uyumluluk denemesi | 1000×600 ve 1366×768 sınandı. 1366×768 boyutunda kaydırma gerekmedi. Windows ölçeği fiziksel olarak %100’e değiştirilmedi. |

Görüntüler yerel `artifacts/007B/preview/` klasöründedir. `01-kontrol-paneli.jpeg`, `02-mutfak-secimi.jpeg`, `03-dar-pencere.jpeg`, `04-bos-listeler.jpeg` ve `05-ana-pencere.jpeg` doğrudan uygulama penceresinden alındı. Yakalama aracı boyutları mantıksal piksel olarak bildirir. Görüntüler Git kapsamı dışındadır.

## İnceleme bulguları ve düzeltmeler

`ponytail-review` ve `ponytail-audit` ile giriş, veri erişimi, para, hata, olaylar ve kaynak ömrü incelendi. Açık kritik veya yüksek öncelikli kod bulgusu saptanmadı.

| Öncelik | Gözlenen sorun | Düzeltme |
| --- | --- | --- |
| Orta | %125 ölçekte alt yükseklik 801 piksele çıkıp 768 pikseli aşıyordu. | Alt sınır ve küçük menü aralıkları azaltıldı. 1366×768 yeniden sınandı. |
| Orta | En dar boyutta Sipariş ve Masa başlıkları ile saat kısalıyordu. | İki liste tam genişliğe alındı. Sütun genişliği otomatik denetime eklendi. |
| Orta | Yükselen satış çizgisi önceki günün tutarıyla kesişiyordu. | Tutarlar çizim alanının altına taşındı. Dar alanda seçili günün tutarı başlıkta gösterilir. |
| Orta | Tıklama sonrasında oklar menüye gidiyordu. Ardından hareketsiz imleç klavye seçimini geri alabiliyordu. | Tıklama odağı grafiğe taşır. Aynı güne ait yinelenen imleç iletileri atlanır. Son sürümde 16 Aralık seçildi, sağ okla 17 Aralık’a ve sol okla 16 Aralık’a dönüldü. Odak çerçevesi 2 birime çıkarıldı. |

## Veri, kaynaklar ve sınırlar

- Kullanıcı veritabanı öncesinde ve sonrasında aynı SHA-256 değerini verdi. Üç geçiş, dört yabancı anahtar, dört benzersiz indeks ve yedi tetikleyici korundu. Bütünlük `ok`, yabancı anahtar ihlali 0. İki kategori, üç ürün, üç masa, sıfır sipariş ve sıfır kalem var.
- Yazma veya yükseltme gerekmediği için kullanıcı dosyasında yedekleme ve değişiklik yapılmadı. SQLite yardımcı günlükleri oluştu. Deneme kayıtları yalnızca geçici veritabanındaydı.
- Bir yenileme tek `Get` çağrısı yapar. Kısa ömürlü bağlam arka planda kapanır. Sayfa geçişi ek okuma yapmaz. Aynı anda ikinci istek başlatılmaz. Boyama kaynakları ve ipuçları bırakılır.
- Son 120 DPI sınamasında geçici veritabanıyla ilk okuma ve panelin bağlanması 224 ms sürdü. Bu süre süreç açılışını içermez. Gerçek Release penceresi açıkken tek ölçümde çalışma kümesi yaklaşık 108 MiB idi. Uzun süreli yük veya bellek testi yapılmadı.
- DevExpress ile geliştirme hakkı açık bir engeldir. [Lisans sınırları](../README.md#devexpress-ve-lisans) geçerlidir. Görsel tasarımcıda DevExpress kullanımı, çoklu monitörde DPI geçişi, ekran okuyucu, yüksek yük ve ilerideki düzenleme formları ayrıca sınanmalıdır.

## 007C doğrulaması

| Denetim | Sonuç |
| --- | --- |
| Debug ve Release | 0 hata ve 0 uyarı. Eski önizleme açıkken kopyalama yeniden denendi. Pencere kapatıldı ve son tam doğrulama temiz geçti. |
| xUnit | Debug 25/25 ve Release 25/25. Başarısız veya atlanan test yok. |
| Bağımsız sınamalar | SQLite çalıştırma testi, EF Core model uyumu, 120 DPI ve 96 DPI arayüz sınamaları geçti. Yeni paket eklenmedi. NuGet taramasında yapılandırılmış kaynaklar açık bildirmedi. |
| Gerçek masaüstü | 1920×1080 fiziksel ekran, %125 ölçek. Normal, büyütülmüş, 1366×768 ve Windows'un uyguladığı 1246×738 civarındaki asgari boyut. Alt+5, fare ile gün seçimi, sağ ok, dikey kaydırma ve F5 sınandı. |
| 96 DPI | Otomatik uyumluluk denemesinde 1000×600 ve 1366×768 pencere sınandı. Sistem ölçeği %100'e alınmadı. |
| Kullanıcı veritabanı | SHA-256 aynı. Üç geçiş, dört yabancı anahtar, dört benzersiz indeks, yedi eşleşen tetikleyici. Bütünlük `ok`, ihlal 0. İki kategori, üç ürün, üç masa ve sıfır sipariş korundu. |

Yalıtılmış gösterim mevcut servislerle beş kategori, yirmi ürün, on iki masa, beş etkin sipariş ve yedi günlük nakit ve kart tahsilatı oluşturdu. Panel yedi boş, beş dolu masa ve test gününde 18 ödeme için ₺22.785,00 ciro gösterdi. Günlük seri sırasıyla 10.880, 19.140, 16.860, 19.740, 20.450, 37.100 ve 22.785 TL idi. Bekliyor, Hazırlanıyor, Hazır ve ayrı uç değer senaryosunda Ödendi satırları görüntülendi. Uç değer sınamasında günlük ₺960.022.785,00 ve ödeme satırında ₺960.000.000,00 okundu. Geçici veritabanı dosyaları kapanışta silindi.

İlk görsel geçişte dar listelerde iç kaydırma ve odaksız tablolarda koyu satır vurgusu görüldü. Listeler içerik boyutuna göre yerleştirildi ve satır vurgusu tablo odağına bağlandı. Son görüntülerde iki listenin beşer satırına dış kaydırmayla erişildi. Uzun Türkçe kart etiketleri ve uç tutar alt boyutta incelendi. NuGet paket koşulu MSBuild ile değerlendirildi. Menü Yönetimi Release çalıştırmasında DevExpress grid veri, seçim ve düzenleme akışı doğrulandı. DevExpress tasarım paketi yerelde mevcut, canlı tasarımcı doğrulaması bekliyor.

Gerçek JPEG görüntüleri `artifacts/007C/preview/` içinde. Boş panel, dolu panel, 1366×768 pencere, asgari boyutta uç tutar, klavye odağı ve uç tutarlı listeler kaydedildi. Ekran okuyucu, monitörler arası DPI geçişi ve uzun süreli yük sınaması bu turda yapılmadı.

## 007E · Referans denetimi

[Onaylı SVG](download.svg) ile çalışan pencere karşılaştırıldı. Koyu yan menü, kırmızı seçim, dört hizalı gösterge, kırmızı satış çizgisi, doluluk halkası, son siparişler ve ürün çubukları doğrulandı. Referanstaki örnekler yerine servislerin sunduğu beş satıra kadar kayıt ve kuruşlu değerler gösteriliyor.

- Yalıtılmış SQLite denemesinde 12 masa, 5 aktif sipariş, o gün 18 ödeme ve ₺22.785,00 günlük ciro görüldü. Ürün adetleri 17, 16, 14, 13 ve 13 olarak sıralandı. Eşit iki adet aynı uzunlukta gösterildi.
- %125 ölçekte 1366×768 pencerede kesilen masa etiketi ve beşinci satır düzeltildi. ₺960.022.785,00 ile tekrar denendi. Alt+4 ile Sipariş Yönetimi yer tutucusu ve klavye odağı sınandı. Satır seçiminin durum rengini gizlemesi düzeltildi.
- Debug ve Release derlemeleri hatasız ve uyarısız tamamlandı. İkisinde de 25 test geçti, başarısız ve atlanan yok. Geçici SQLite ve 120 DPI ile 96 DPI benzetimindeki arayüz sınamaları geçti. EF Core bekleyen model değişikliği bulmadı.
- Asıl dosyanın SHA-256 değeri değişmedi. Bütünlük sonucu `ok`, yabancı anahtar ihlali yok. Üç geçiş ve yedi tetikleyici kaynakla eşleşti. Görüntüler yerel `artifacts/007E/preview/` klasöründe.

## 008A · Yönetim ekranları

Gerçek pencere önce asgari ve 1366×768 boyutlarında, ardından normal ve büyütülmüş olarak incelendi. Fiziksel ekran 1920×1080, %125 ölçekliydi. 96 DPI ayrıca benzetimle otomatik sınandı. Kaydedilen görüntü boyutları ölçek ve pencere çerçevesi nedeniyle dış ölçüden farklıdır.

- 5 kategori, 21 ürün, 12 masa, 5 açık sipariş ve 102 ödemeyle geçici veritabanı kullanıldı. Uzun Türkçe ad, ₺1.234.567,89 fiyat, kategori seçimi, arama, sonuçsuz liste, düzenleme, onay ve alan hatası görüldü.
- Kullanılmayan bir ürün silindi. Siparişte kullanılan Ayran için silme reddedildi. Tatlılar pasife alınıp yeniden etkinleştirildi. Masa 6 pasife alınınca Alt+1 ile panelde 5 boş, 5 dolu masa görüldü.
- İlk tur sonrası iletişim kutusunun ölçeklendirmesi, seçili kaydın bildirimi ve dolu masa açıklaması iyileştirildi. Son turda kırmızı satır işareti ve 1366×768 boyutunda 12 kartın birlikte sığması doğrulandı.
- Kaydetme ve geçersiz girişlerin ayrıntılı sınaması gerçek formları açan [yönetim sınamasında](TEST_RAPORU.md) yapıldı. Masaüstü aracı iletişim kutularında metin girişi için güvenilir sonuç vermedi. Yerel görüntüler `artifacts/008A/preview/` altında.

Başlangıç ve bitişte gerçek dosyanın SHA-256 değeri ve son yazma zamanı eşleşti. Veritabanı bütünlüğü `ok`, yabancı anahtar ihlali yok. Üç geçiş, dört benzersiz indeks, dört yabancı anahtar ve yedi tetikleyici korundu.

### Dolu masa kapasitesi

1366×768 gösterim penceresinde dolu masa seçildi, Düzenle açıldı ve Kaydet ile listeye dönüldü. Sil ve Pasife Al kapalıydı. Siparişi Görüntüle düğmesi 008B açıklamasıyla görünür ve devre dışıydı. Sayısal giriş masaüstü aracından iletişim kutusuna ulaşmadı. Ayrı WinForms sınaması kapasiteyi 8’den 9’a değiştirip veritabanından tekrar okur. Masa numarasının salt okunur, kapasitenin ilk odak ve açık sipariş bağlantısının aynı olduğunu denetler.

### Dolu masayı düzenleme ve boşaltma

Son 008A güncellemesinde dolu masanın numarası ve kapasitesi aynı formda düzenlenir. WinForms sınaması yeni değerleri kaydeder ve açık siparişin açılış numarasını doğrular. Geçici SQLite gösteriminde iptalden vazgeçildiğinde masa dolu kaldı. Bekleyen #103 numaralı sipariş için ₺910,00 tutar gösterildi. Açık iptal onayı sonrası dolu masa sayısı 5’ten 4’e, boş masa sayısı 6’dan 7’ye değişti. Pano #103 kaydını İptal edildi olarak gösterdi ve ciro ₺22.785,00 olarak kaldı. Hazır #107 numaralı sipariş için 008B ödeme bildirimi görüldü ve masa dolu kaldı.

## 008B · Gerçek masaüstü

Yalıtılmış gösterimde Garson, Aşçı ve Yönetici gerçek giriş formlarıyla açıldı. Garson Masa 1 için Sütlaç ve Türk Kahvesi ekledi ve adedi değiştirdi. #3 numaralı sipariş ₺245,00 ile mutfağa gönderildi. Aşçı siparişi hazırlamaya aldı, ardından hazır olarak işaretledi. Mutfak görünümünde tutar yoktu. Garson yeniden giriş yapıp Kart yöntemini seçti ve yerel ödemeyi açıkça onayladı. Masa 1 müsait oldu. Yönetici panelinde ₺245,00 ciro, 1 ödenen sipariş ve #3 geçmiş kaydı göründü. Yönetici Masa 3'ü seçip Masayı Boşalt ile #2 hesabının önceden seçildiğini doğruladı. Bu ikinci hesaba ödeme yapılmadı.

Masaüstü %125 ölçekli 1920×1080 ekranda normal, küçültülmüş ve ekranı kaplayan pencerelerde incelendi. Otomatik rol yerleşimleri ayrıca 1366×768, 1920×1080 ve asgari boyutta, %125 ve %100 benzetiminde geçti. Görseller yerelde `artifacts/008B/preview/` altında bulunur. Gösterim kayıtları kullanıcının asıl veritabanına yazılmadı.
