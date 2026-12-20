# Geliştirme durumu

Dal `feature/backend-ai-integration`. Temel sürüm `9b2e1b3`. Her satır kendi doğrulamasını kaydeder. Son kaydın kimliği için `git log -1 --oneline` çalıştırın.

| Aşama | Tamamlanan iş ve doğrulama | Sıradaki iş |
| --- | --- | --- |
| A (1804fa5) | Yüklenmeyen kalemlerde sıfır toplam ve geçmişi değiştirme hataları tekrarlandı, düzeltildi. İki geçiş, yinelenen kurulum, veri sınırları, kalıcılık ve Debug derlemesi geçti. | B için menü, masa, sipariş ve istatistik servisleri |
| B1 (ba665f3) | Menü ve masa işlemleri, Türkçe ad denetimi ve etkinlik kuralları tamamlandı. Yalıtılmış SQLite ile 6 test geçti. | Sipariş, mutfak ve ödeme |
| B2 (f968186) | Bekleyen sipariş düzenleme, mutfak, iptal, nakit ve kart kaydı tamamlandı. 11 test geçti. Fiyat yeni satır eklendiğinde sabitlenir. | Kontrol paneli |
| B3 (d575278) | Kontrol paneli, Türkiye gün sınırları, ödeme anı ve yedi günlük ciro doğrulandı. 13 test geçti. | C ile durum değişikliklerini modelde kapsülle |
| C (eeda93f) | Durum ve kapatma kuralları Order içinde kapsüllendi. Arayüzler ve değiştirilebilir saat OOP belgesinde açıklandı. 13 test ve bağımsız SQLite denetimi geçti. | Eşzamanlılık ve hata testleri |
| D (483833e) | 19 xUnit testi geçti. İki eşzamanlı açılış ve ödeme, ikinci satır hatasında geri alma ve eski şemadan yükseltme doğrulandı. | ML.NET tahmin ve testleri |
| E (f4531c4) | ML.NET SDCA, geçici veritabanındaki ödemeler ve ayrı sentetik seriyle sınandı. 22 test geçti. Sentetik MAE 246,00 TL, RMSE 309,12 TL. | UI sözleşmelerini ve kurulumu belgele |
| F (5abf4a0) | Başlatma, Türkçe etiketler ve ekran eşlemesi hazır. Debug derlemesi ve 22 test geçti. Mevcut WinForms başlangıcı korundu. | Bağımsız bulguları ve kalite denetimini tamamla |
| G (f15fdb1) | Bağımsız inceleme ve denetim bulguları giderildi. Ürün ve masa etiketi geçişi eklendi. Debug ve Release ayrı ayrı 25/25 geçti. SQLite denetimi ve geçiş uyumu başarılı. | Belgeleri ve teslim doğrulamasını tamamla |
| H (0c1d9ec) | README, MVP ve dokuz teknik belge güncellendi. Yerel bağlantılar, kod blokları ve Git farkı kontrol edildi. | DevExpress çalışma zamanını doğrula |
| 007A | DevExpress.Win 26.1.5, üç yerel geçiş ve yedi tetikleyici doğrulandı. Debug ve Release açıldı, her birinde 25/25 test geçti. Modern Red Hospitality belgelendi. | Uygun geliştirme lisansını ve tasarımcı desteğini doğrula |

007A denetimi tamamlandı ve geliştirme dalına gönderim onaylandı. Mevcut yerel veritabanı salt okunur incelendi. Deneme bitişi 18 Ocak 2027. Uygulama geliştirme hakkı henüz doğrulanmadı. Deneme dosyalarının yeniden dağıtımı yasaktır. [Lisans koşulları](../README.md#devexpress-ve-lisans)

Grafik ekranlar bekliyor. `main` dalına birleştirme için ayrıca onay gerekiyor.
