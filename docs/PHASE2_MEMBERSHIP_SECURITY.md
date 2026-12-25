# Faz 2 üyelik, token ve e-posta tasarımı

## Kapsam ve mevcut mimari
MVC/Razor, AppUser ve mevcut AccountService korunur. Yeni üyelik işlemleri IMembershipService/MembershipService; kullanıcı kayıtları IMemberService/MemberService; kuyruk IEmailService/QueuedEmailService üzerinden eklenmiştir. .NET 9 ve paket sürümleri değişmemiştir.

## Kayıt ve doğrulama
RegisterDto yalnız ad, soyad, e-posta ve parola alanlarını kabul eder. Rol veya doğrulandı bilgisi istemciden alınmaz; self-register her zaman Customer, aktif ve e-posta doğrulanmamış hesap oluşturur. RequiresEmailConfirmation=true olduğu için doğrulanana kadar giriş yapılamaz. E-posta küçük harfe normalize edilir; Email_unique index'i paralel kayıtları engeller.

Mevcut yönetici tarafından oluşturulmuş hesaplar için RequiresEmailConfirmation varsayılan false'dur. Bu uyumluluk kuralı eski yönetici/kullanıcı hesaplarını sessizce kilitlemez. Yeni kendi kaydını yapan hesaplar doğrulamayı atlayamaz. Rol ve aktiflik yine her cookie doğrulamasında kontrol edilir.

## Token biçimi ve saklama
- RandomNumberGenerator ile 32 rastgele byte; Base64Url biçiminde 43 karakter.
- AppUser belgesinde yalnız SHA-256 hash'i, UTC bitiş zamanı ve üretildiği SecurityStamp tutulur.
- VerificationToken, ResetToken ve EmailChangeToken ayrı alanlardır; bir amaç için üretilen token diğerinde kullanılamaz.
- Doğrulama varsayılan 1440 dakika, reset 30 dakika; konfigüre edilebilir.
- GET bağlantısı yalnız form gösterir. Tüketme POST + antiforgery gerektirir.
- Geçersiz, tüketilmiş, süresi dolmuş, pasif/bulunamayan hesaba ait token tüketiminde genel InvalidToken cevabı kullanılır.
- Sayfalarda no-store, noindex ve no-referrer başlıkları vardır.
- PublicBaseUrl konfigürasyondan gelir; Request.Host kullanılmaz. HTTPS veya yerel loopback HTTP kabul edilir.

## Atomik tüketim
MongoDB Standalone üzerinde tek AppUser belgesinin koşullu UpdateOne işlemi kullanılır. Filtre kullanıcı ID'si, aktiflik, token hash'i, bitiş zamanı ve SecurityStamp'i eşleştirir. Aynı yazma token'ı temizler ve hesabı/parolayı günceller. Paralel isteklerden yalnız biri başarılı olur.

Reset ve parola değişimi yeni SecurityStamp üretir; eski reset/doğrulama/değişiklik token'larını temizler. Kritik kullanıcı yazmaları W1+journal onayı ister. Çok belgeli transaction veya replica set kullanılmaz.

## Oturum güvenliği
Cookie NameIdentifier/Name/Role yanında security_stamp claim'i içerir. Her istekte kullanıcı aktifliği, rol ve stamp DB'den tekrar kontrol edilir. Rol değişikliği, pasifleştirme veya yeni stamp mevcut cookie'yi reddettirir. Tüm oturumlardan çıkma tüm stamp'e bağlı oturumları geçersizleştirir; fiziksel oturum/IP listesi tutulmaz.

5 yanlış parola sonrası 15 dakikalık hesap kilidi; girişte IP bazlı, hesap işlemlerinde kullanıcı/IP bazlı rate limit vardır. Parola güncellemesi mevcut parolayı gerektirir. Yönetici tarafından parola değiştirildiğinde de stamp yenilenir. Salt okunur DTO'lar hash/token/stamp taşımaz.

## E-posta bekleme kuyruğu
SMTP bu fazda bağlı değildir. QueueAsync yalnız EmailOutbox kaydı oluşturur; dönen durum AwaitingTransport'tur. Sent veya Delivered döndürülmez.

Alıcı, bağlantı, token ve ileti gövdesi System.Text.Json ile serileştirilip Data Protection'ın Stayholm.EmailOutbox.v1 amacıyla şifrelenir. Admin ekranı yalnız amaç/durum/zaman metadata'sını gösterir; ham bağlantı ve şifreli gövde bile ekrana taşınmaz. Development Windows key ring'i Faz 1'deki DPAPI korumasını kullanır. Üretim key store/izin/rotasyon ayarı ayrıca gereklidir.

Outbox ExpiresUtc TTL index'i süresi dolan kuyruk içeriğini temizler. TTL gecikmeli olabilir; token geçerliliği her zaman sunucu zamanı ile ayrıca kontrol edilir. Kullanıcı koleksiyonunda TTL kullanılmaz.

Token üretimi ile kuyruk yazımı iki belgedir; Standalone'da aralarında transaction yoktur. Kuyruk yazılamazsa hesap/token oluşmuş olabilir; başarıyla e-posta gönderildiği söylenmez. Cooldown sonrası resend yeni token üretip kuyruğa alabilir. Contact yanıtında ReplyPreparing durumu ve deterministik outbox anahtarı kesilen işlemin tekrarını sağlar.

## E-posta/tercih ve bildirim ayrımı
Profil e-postası doğrudan formdan değiştirilmez. Mevcut parola doğrulanır, PendingEmail saklanır; yeni adrese ait token tüketilince gerçek Email değişir ve oturumlar geçersizleşir. Kullanıcı profil DTO'sundan rol/doğrulandı durumu yazılamaz.

EmailNotifications/MarketingConsent tercihler olarak saklanır; SMTP bağlıymış gibi davranılmaz. Newsletter ayrı açık onay ve double opt-in akışıdır; pazarlama tercihi tek başına kişiyi abone yapmaz.

Uygulama içi bildirimler gerçek DB kayıtlarıdır. Rezervasyon/iptal/iade durumları ve Admin tarafından kullanıcıya yayınlanan bildirimler desteklenir. Tekrarlı olaylar deterministik _id ile çoğalmaz. Bu kayıtlar e-posta teslimatı değildir.

## Sınırlar ve Faz 5
Gerçek mailbox/SMTP teslimatı test edilmedi. SMTP fazında ayrı taşıma worker'ı, retry/backoff, teslimat gözlemi, idempotency ve süresi dolmuş/geçersizleşmiş token'ın gönderilmemesi tasarlanmalı. Bir kuyruk kaydı kesin teslimat veya exactly-once e-posta garantisi değildir. Operatörlerin token'ı görebileceği açık bir debug endpoint'i eklenmedi.

