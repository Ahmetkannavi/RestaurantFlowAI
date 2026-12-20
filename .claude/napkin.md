# Kalıcı çalışma notları

## Veri güvenliği

1. **[2026-12-20] Yalıtılmış testler**
   Uygulama verisini korumak için benzersiz geçici SQLite yolu, açık yabancı anahtar denetimi ve kapalı havuzlama kullan.
2. **[2026-12-20] Sipariş geçmişi**
   SQLite tablo yenilemelerinde özel tetikleyicileri yeniden kur ve geçmiş koruma testlerini çalıştır.
3. **[2026-12-20] Parasal hesap**
   Kuruş dönüşümünü veri katmanına bırak. Toplam için tüm kalemleri ve kayıtlı birim fiyatları kullan.

## Doğrulama

1. **[2026-12-20] Eski şema sınaması**
   Yükseltme testinde önceki sürüme ait sütunları açıkça belirterek SQL ile örnek kayıt ekle. Güncel EF modeliyle okumayı geçişten sonra yap.
2. **[2026-12-20] Satış günü**
   Ciroyu ödeme saatine göre Türkiye yerel gününe yaz. Tahminde bugünden önce kapanmış günleri kullan.
