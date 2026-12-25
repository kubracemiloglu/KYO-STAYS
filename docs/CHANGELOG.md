# Değişiklik günlüğü
## Faz 1 — 2026-12-24
- Mevcut kaynaklar hash manifest ve dizin yapısını koruyan ZIP ile yedeklendi.
- MongoDB salt okunur topoloji/BSON denetimi ve AirbnbDb BSON/konfigürasyon yedeği alındı.
- Replica set önerisi kullanıcı tarafından geri çekildi. Sunucu Standalone kaldı; Windows servis veya port değişikliği yapılmadı.
- Kanıtlanan CS0433 için yalnız MongoDB.Driver.Core 2.30.0 referansı, kullanıcının ayrı onayıyla kaldırıldı.
- .NET 9, Driver/Bson 3.14.1 ve AutoMapper 13.0.1 korundu.
- Güvenlik, yedi case modülü, dinamik kullanıcı ekranları, batch ilişkiler ve Localization eklendi.
- Standalone atomik takvim, süreli hold, kalıcı Pending, JPY snapshot ve idempotent projection recovery eklendi.
- Ayrı test veritabanında otomatik testler eklendi.
- Git init/config/commit/push yok; .gitignore yalnız öneri dosyası olarak hazırlandı.


## Faz 2 — 2026-12-24
- Faz 1'in 232 kaynak dosyası hash ve ZIP ile yedeklendi; 46 test yeniden geçti.
- Kayıt/doğrulama/reset/e-posta değişikliği; güvenli token ve stamp tabanlı oturum geçersizleştirme eklendi.
- Şifreli, henüz gönderilmemiş e-posta kuyruğu ve metadata Admin ekranı eklendi.
- Kullanıcı paneli, favori, karşılaştırma, yorum, iptal/iade, bildirim, profil/güvenlik/tercih ekranları eklendi.
- Yedi içerik modülü, ileti/newsletter/aktivite ve Admin bildirim yönetimi eklendi.
- Resmî/turistik bölge ayrımı ve çoklu resmî bölge referansları desteklendi.
- Yorum edit ve moderasyonu ortak sürüm kontrolüne bağlandı; eski onayın yeni içeriği yayınlaması engellendi.
- Yeni alanlar ve kaynaklar mevcut mimarinin üzerine eklendi; framework/paket sürümleri aynı.
- 41 yeni test ile toplam 87 test başarılı. Manuel kontroller Faz 7'ye bırakıldı.
- SMTP teslimi/ücretli servis/gerçek ödeme yok. Servis/port/Git/LinkedIn işlemi yapılmadı; Faz 3'e geçilmedi.

