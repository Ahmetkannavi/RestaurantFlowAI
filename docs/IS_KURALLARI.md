# İş kuralları ve kararlar

## Sipariş yaşam döngüsü

```mermaid
stateDiagram-v2
    [*] --> Pending : Etkin ve boş masa
    Pending --> Preparing : Geçerli kalemler
    Preparing --> Ready : Hazırlık bitti
    Ready --> Paid : Nakit veya kart
    Pending --> Cancelled : İptal
    Preparing --> Cancelled : İptal
    Paid --> [*]
    Cancelled --> [*]
```

1. Servis görevlisi etkin ve müsait masayı seçer. Tek masaya aynı anda tek açık sipariş düşer. Boş sipariş bekleyebilir. Mutfağa geçiş için pozitif fiyatlı kalem gerekir.
2. Beklerken ürün eklenebilir, adedi değişebilir veya satır kaldırılabilir. Her ekleme ayrı satırdır. Adet düzenlemesi aynı satırın kayıtlı fiyatını korur. Yeni satır güncel fiyatı alır.
3. Kategori veya ürün pasife alınırsa önceden kabul edilmiş satır hazırlanabilir. Yeni satış ve adet artırımı engellenir. Bekleyen satır azaltılabilir veya kaldırılabilir.
4. Mutfak siparişi hazırlamaya alır, ardından hazır olarak işaretler. İptal yalnızca beklerken veya hazırlanırken mümkündür. Hazır siparişte tek kapanış yolu ödemedir.
5. Kapanan sipariş geçmişe geçer. Durum, ürün, miktar ve tahsilat değiştirilemez. Dolu masa bilgisi açık siparişten türetilir.

## Hesap

```mermaid
flowchart TD
    Bill["Hesabı oku"] --> Check{"Hazır, geçerli kalemler ve yöntem var mı?"}
    Check -->|Hayır| Reject["Türkçe doğrulama hatası"]
    Check -->|Evet| Write["Paid, yöntem ve UTC kapanışını kaydet"]
    Write --> Commit{"İşlem onaylandı mı?"}
    Commit -->|Hayır| Rollback["Geri al ve hatayı bildir"]
    Commit -->|Evet| Free["Açık sipariş sona erer, masa müsait olur"]
```

`Cash` ve `Card` yerel ödeme kaydıdır. Tutar, satırların birim fiyat ve adet çarpımlarının toplamıdır. Pozitif fiyat kuruşun tam katı olmalıdır. Fiyat ve tek sipariş üst sınırı 92.233.720.368.547.758,07 TL'dir. Kuruşlar tam olarak toplanır. Günlük ortalama hesap iki basamağa, yarım kuruşta yukarı yuvarlanır.

## Menü ve masa

- Adlar kırpılır, Unicode normalleştirmesi yapılır ve 100 karakterle sınırlanır. Aynı kategoride yinelenen ürün adı kabul edilmez. Pasif kayıtlar da adlarını korur.
- Ürün oluşturma ve tam güncelleme etkin kategori gerektirir. Kategorinin pasife alınması alt ürünlerin kendi etkinlik seçimini korur. Ürünü bulunan kategori, siparişte kullanılan ürün ve geçmişi bulunan masa silinemez.
- Masa numarası benzersiz, numara ve kapasite pozitiftir. Dolu masanın numarası ve kapasitesi değiştirilebilir. Sipariş masa kimliğine bağlı kalır ve açılışta kaydedilmiş masa numarası korunur. Açılış numarası eksik sipariş varsa yeniden numaralandırma engellenir.
- Açık sipariş bulunan masa pasife alınamaz. Sipariş geçmişi bulunan masa silinemez. Masayı Boşalt, açık siparişin durumunu ve tutarını gösterir. Bekleyen veya hazırlanan sipariş açık onayla iptal edilir. Onaylanan durum ve kalemler yazma işlemi içinde yeniden karşılaştırılır. Kayıt ve kalemler geçmişte saklanır. Hazır siparişte ödeme alınana kadar masa dolu kalır.

## Günlük göstergeler

Türkiye saatiyle gün başlangıcı dahil, ertesi gün başlangıcı hariç tutulur. Bugünkü ciro, adet, ortalama ve en çok satan beş ürün ödeme kapanışına dayanır. Sıralama satır miktarına göredir. Ad değişirse ürün kimliği ve kayıtlı ad birlikte gruplandırılır. Son beş sipariş açılış zamanına göre tüm durumlardan gelir. Yedi günlük ciro bugünü içerir. Tahmin ise yalnızca biten günleri kullanır.

## 008B · Çalışma alanları

Yönetici mevcut yönetim ve operasyon işlevlerini kullanır. Garson etkin menüyü, masaları, siparişleri ve ödemeyi kullanır. Aşçı yalnızca fiyat içermeyen mutfak fişlerini ve izinli hazırlık geçişlerini kullanır.

Yeni sipariş gönderime kadar taslaktır. Gönderme işlemi fiyatı ve ürün adını güncel menüye karşı doğrular, boş masada tek işlemle siparişi açar. Bekleyen sipariş kalemleri değiştirilebilir. Hazırlık başladıktan sonra kalem eklenmez. Nakit ve Kart yerel ödeme kaydıdır. Yalnızca hazır sipariş ödenebilir. Ödeme veya izinli ve onaylanmış iptal siparişi kapatır. Geçmiş fiyatlar saklanır.
