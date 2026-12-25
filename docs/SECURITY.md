# Güvenlik ve açık riskler
Uygulananlar: cookie authentication, Admin rolü, global AutoValidateAntiforgeryToken, ModelState, DTO validasyonu, ObjectId kontrolü, giriş/rezervasyon rate limiting, Razor encoding, güvenli yerel dönüş adresi, HTTPS/yerel görsel URL allowlist'i, CSV formül enjeksiyonu önlemi, kullanıcı sahipliği kontrolü, hassas DTO projection ve güvenli cookie ayarları.

Development DataProtection anahtarları Stayholm/.data/keys altında Windows DPAPI ile korunur. Üretimde kalıcı ve uygun erişim izinleriyle korunan key store ayrıca yapılandırılmalıdır. .data klasörü Git'e dahil edilmemelidir.

## Açık riskler
- Kullanıcı kararıyla net9.0 korunur. Microsoft .NET 9 desteği 10 Kasım 2026'da bitti: https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core
- AutoMapper 13.0.1 için NU1903: GHSA-6vhm-j9h7-f9gh, GHSA-gpwp-5797-mjff, GHSA-rvv3-g6hj-g44x. Uyarılar bastırılmadı, sürüm izinsiz yükseltilmedi. Mevcut eşlemeler düz DTO'lardır; bu, paketin güvenlik bulgusunu kapattığımız anlamına gelmez. Üretim öncesi sürüm/API/lisans değerlendirmesi gerekli.
- Mevcut MongoDB localhost'a bağlı ve konfigürasyonda authentication tanımlı değil. Ağ erişimi genişletilmedi. Üretim için authentication/TLS ve işletim güvenliği ayrı görevdir.
- Takvim/projeksiyon eventual consistency ve 1000 entry sınırı vardır.
- CSP, kapsamlı dosya yükleme ve üretim sertleştirmesi sonraki kapsamda; güvenlik sertifikasyonu iddia edilmez.

User Secrets ID csproj'da tanımlıdır. Örnek ortam anahtarları: DatabaseSettingsKey__ConnectionString, DatabaseSettingsKey__DatabaseName, Reservation__HoldMinutes. Gemini/SMTP anahtarları henüz eklenmedi.

artifacts altında BSON yedeği ve yerel kaynak arşivi vardır; yayınlanmamalıdır. Üst kullanıcı .git dizini kullanılmadı; Git init/commit/push çalıştırılmadı.


## Faz 2 güncellemesi
Token'lar 32 rastgele byte'tan üretilir; AppUser içinde hash/expiry/stamp saklanır. Verification/reset/email-change alanları ayrıdır. Kritik kullanıcı ve newsletter yazmaları tek belge atomikliği ile W1+journal kullanır. GET token tüketmez; POST+antiforgery gerekir. Ham token, parola ve e-posta bağlantısı aktivite loguna yazılmaz.

SecurityStamp cookie'de ve DB'de karşılaştırılır; rol/aktiflik her istekte kontrol edilir. Beş yanlış parolada 15 dakika kilit vardır. Register rolü Customer'a sabittir. Profil güncellemesi rol/e-posta doğrulama alanlarını yazmaz. User/Admin yorum işlemleri ortak ReviewVersion kontrolü kullanır.

EmailOutbox gövdesi Data Protection ile şifrelenir; Admin yalnız metadata görür. SMTP bağlı değildir; kuyruk gerçek gönderim sayılmaz. Expiry TTL yalnız outbox'tadır, kullanıcı belgesinde değildir. Üretim key storage/rotasyon ve taşıma worker'ı Faz 5/7'de gereklidir.

Güvenlik audit'i best-effort'tur; işlem başarılı olduktan sonra log yazılamaması ayrı uyarı olarak kaydedilir. Farklı MongoDB belgelerinde transaction veya tam olay teslimatı garantisi yoktur. Hesap/kuyruk ayrımında resend, ileti yanıtında hazırlık durumu ve idempotency anahtarı kullanılır.

87 test geçti; bu bir güvenlik sertifikasyonu veya üretime hazır olma garantisi değildir. .NET 9 ve AutoMapper riskleri kapanmamıştır. Manuel kullanıcı kontrolleri Faz 7'ye bırakılmıştır. Ayrıntılar için [üyelik güvenliği belgesine](PHASE2_MEMBERSHIP_SECURITY.md) bakın.

