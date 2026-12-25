# Authentication ve Authorization
Mevcut AppUser korunur. AccountService, ASP.NET Core PasswordHasher<AppUser> ile tuzlu ve sürümlü parola hash'i üretir. Düz metin parola saklanmaz. Başarılı girişte LastLoginDate güncellenir.

CookieAuthentication şemasında NameIdentifier, Name ve Role claim'leri bulunur. Admin controller'ları [Authorize(Roles="Admin")] ile korunur. Her cookie doğrulamasında hesabın aktifliği ve rolü MongoDB'den güvenli projection ile tekrar kontrol edilir. Cookie HttpOnly/SameSite=Lax; üretimde Secure zorunludur.

Giriş endpoint'i IP başına dakikada 8 istekle sınırlıdır. Hatalı giriş genel mesaj döndürür. Geçerli yerel returnUrl dışına yönlendirme yapılmaz. Remember Me 7 gün, normal oturum 8 saattir. Logout POST'tur.

ResultAppUserDto ve GetByIdAppUserDto PasswordHash içermez. Kullanıcı oluşturma/düzenleme modeli güvenli yeni UserEditModel'dir. Eski Create/Update DTO'larına Password alanı eklenmiş; legacy PasswordHash girdisi yazma akışında kullanılmaz.

İlk yönetici için tools/Stayholm.Diagnostics --bootstrap-admin komutu hazırlanmıştır. E-posta ve parola yalnız KYO_BOOTSTRAP_EMAIL / KYO_BOOTSTRAP_PASSWORD ortam değişkenlerinden okunur. Önceden Admin varsa komut reddeder; bilinen varsayılan parola yoktur. Komut henüz AirbnbDb üzerinde çalıştırılmamıştır.

Kayıt olma, e-posta doğrulama, parola sıfırlama ve kullanıcı paneli Faz 2'de eklenmiştir; güncel tasarım PHASE2_MEMBERSHIP_SECURITY.md'dedir. Aktif Admin hesabını yanlışlıkla kapatmayı önlemek için rol düşürme/pasifleştirme koruması sürer.

tools/Bootstrap-Admin.ps1, komutun etkileşimli güvenli giriş yardımcısıdır. Parolayı Read-Host -AsSecureString ile alır, alt işlem süresince ortam değişkenine verir ve sonunda önceki ortamı geri yükler. Bu script uygulama hesabı oluşturur; Windows servisini veya işletim sistemi kullanıcılarını değiştirmez.

