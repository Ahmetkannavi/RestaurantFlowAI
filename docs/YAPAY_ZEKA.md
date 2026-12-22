# Yapay Zeka Destekli Günlük Satış Tahmini

Yönetici oturumunda **Yapay Zeka** menüsünü açın. Restoran verilerini veya sentetik gösterim verisini seçip **Tahmini Çalıştır** düğmesine basın. Akademik gösterim oturumunda ilk seçenek gösterim veritabanındaki ödenmiş siparişleri kullanır. Sentetik seçenek veritabanına kayıt eklemez. Ekranda hedef tarih, tahmini ciro ve geçmiş değerlendirmesi için modelin ve haftalık kıyasın MAE ve RMSE değerleri görünür. Gerçek geçmiş yetersizse ekran servis mesajını gösterir. Sentetik veriye geçmek için kaynağı yeniden seçin.

`ISalesForecastService.ForecastToday()` Türkiye saatine göre bugünün toplam satışını tahmin eder. Dünden geriye en fazla 365 tamamlanmış gün içindeki ilk ödemeden başlar. Yalnızca `Paid` siparişlerin kapanış günü ve kalem tutarları kullanılır. Aradaki kayıtsız günlerin cirosu sıfır kabul edilir. Bugünkü kısmi satışlar dışarıda kalır.

En az **56 ardışık takvim günü** ve ilk yedi günle son 14 gün çıkarıldıktan sonra eğitimde en az **21 pozitif satış günü** gerekir. Geçmiş yetersizse servis Türkçe hata döndürür. Gösterim verisine geçmek ayrı ve açık bir seçimdir.

## Eğitim ve sınama

1. ML.NET 5.0.1 ile yerel SDCA doğrusal regresyonu eğitilir. Özellikler haftanın günü için yedi gösterge, gün sıra numarası / 365, bir ve yedi gün önceki ciro ve önceki yedi günün ortalamasıdır.
2. İlk yedi gün geçmiş sağlar. Son 14 gün kronolojik olarak ayrılır. Ölçek, eğitim aralığındaki en büyük cirodur. Her sınama günü için yalnızca önceki günlerde bilinen gerçekleşmeler kullanılır. Bu, art arda bir günlük tahminleri ölçer.
3. MAE mutlak hataların ortalaması, RMSE hata kareleri ortalamasının kareköküdür. İkisi de TL cinsindendir. Aynı günler için yedi gün önceki ciro karşılaştırma tahminidir.
4. Son tahmin için tüm tamamlanmış günlerle yeniden eğitim yapılır. Negatif sonuç sıfıra sınırlandırılır. Model her çağrıda sabit tohumla (42) ve tek eğitim iş parçacığıyla üretilir. Model dosyası tutulmaz. ML girdileri yaklaşık sayılardır. Tahmin tutarı ödeme hesaplarına girmez.

## Sentetik gösterim

`ForecastDemo()`, `DemoSales.Generate()` ile 5 Ocak 2026'dan başlayan **112 sentetik gün** üretir. Başlangıç 4.500 TL, günlük artış 12 TL, hafta sonu eki 1.800 TL, sabit tohumlu günlük sapma −350 ile +350 TL arasındadır. Bu üretim yalnızca bellekte yapılır. Sonuçta `Source = SyntheticDemo` ve “Sentetik gösterim verisi” etiketi bulunur.

Değerlendirme modelinde 91 eğitim satırı ve 14 sınama günü kullanıldı. Tüm geçmişten elde edilen 105 satırla eğitilen son modelin 27 Nisan 2026 tahmini **5.748,86 TL** çıktı.

| Yöntem | MAE (TL) | RMSE (TL) |
| --- | ---: | ---: |
| ML.NET SDCA | 246,00 | 309,12 |
| Önceki haftanın aynı günü | 251,64 | 300,94 |

Modelin ortalama mutlak hatası daha düşük, RMSE değeri daha yüksektir. Gerçek restoran performansı henüz ölçülmedi. Kısa geçmiş, kayıtsız günler, tatiller, kapanışlar ve ani fiyat değişiklikleri sonucu etkileyebilir. Gerçek kullanımda iki hatayı da izleyin.

Ölçümü tekrarlamak için depo kökünde `dotnet test --filter FullyQualifiedName~DemoTrains --logger "console;verbosity=detailed"` çalıştırın.
