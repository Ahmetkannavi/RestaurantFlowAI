# Geliştirme durumu

Dal `feature/backend-ai-integration`. Temel sürüm `9b2e1b3`. Her satır kendi doğrulamasını kaydeder. Son kaydın kimliği için `git log -1 --oneline` çalıştırın.

| Aşama | Tamamlanan iş ve doğrulama | Sıradaki iş |
| --- | --- | --- |
| A (1804fa5) | Yüklenmeyen kalemlerde sıfır toplam ve geçmişi değiştirme hataları tekrarlandı, düzeltildi. İki geçiş, yinelenen kurulum, veri sınırları, kalıcılık ve Debug derlemesi geçti. | B için menü, masa, sipariş ve istatistik servisleri |
| B1 (ba665f3) | Menü ve masa işlemleri, Türkçe ad denetimi ve etkinlik kuralları tamamlandı. Yalıtılmış SQLite ile 6 test geçti. | Sipariş, mutfak ve ödeme |
| B2 | Bekleyen sipariş düzenleme, mutfak, iptal, nakit ve kart kaydı tamamlandı. 11 test geçti. Fiyat yeni satır eklendiğinde sabitlenir. | Kontrol paneli |

B sürüyor. Kalem düzenleme sadece beklerken, iptal beklerken veya hazırlanırken yapılır. Bilinen engel yok. B3–H bekliyor.
