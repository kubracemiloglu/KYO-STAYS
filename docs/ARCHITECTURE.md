# Mimari
Uygulama tek ASP.NET Core MVC projesidir. Stayholm.Tests aynı solution'da ayrı test projesidir. Mevcut namespace'ler topluca değiştirilmemiştir.

- Mevcut CRUD servisleri ve arayüzleri korunur.
- MongoContext istemciyi paylaşır; koleksiyon adlarını DatabaseSettings'ten alır.
- PhaseOneQueryService, ilişkili adları batch sorgular ve Dictionary ile birleştirir.
- BookingService yalnız rezervasyon iş kuralları ve atomik takvimi yönetir.
- AccountService güvenli giriş ve kullanıcı yazma akışıdır; PasswordHasher kullanır.
- CancellationService iptal kararı ve deterministik iade simülasyonu akışını yönetir.
- OperationExceptionFilter beklenen iş/veritabanı hatalarını lokalize eder.
- ActivityLogFilter başarılı mutasyonları parola veya form gövdesi olmadan kaydeder.

Admin Layout ve mevcut ViewComponent sınıfları korunmuştur. Reservation ekranlarının tekrar eden HTML kabuğu ortak layout'a alınmıştır. SQL JOIN ve MongoDB $lookup kullanılmaz.

Önemli sınır: BookingCalendars müsaitliğin otoritesidir; Reservations okunabilir bir projeksiyondur. İki ayrı belgede transaction garantisi iddia edilmez. Ayrıntılar RESERVATION_ALGORITHM.md'dedir.


## Faz 2 katmanları
MembershipService yeni üyelik iş mantığını; MemberService owner filtreli okuma/yazmaları; NotificationService idempotent bildirimleri; CatalogService typed içerik CRUD'unu; EngagementService ileti/abonelik akışlarını yönetir. PhaseTwoMapping ayrı AutoMapper profilidir. CatalogModules sabit modül/collection allowlist'idir.

AccountController mevcut Login/Logout davranışını korur; ek action'lar AccountMembershipActions.cs partial dosyasındadır. Kullanıcı ekranları mevcut ortak layout'u kullanan _MemberLayout üzerinden sunulur. Yeni Admin modülleri mevcut sidebar ve Admin Layout'a bağlanır.

PortalSettingsService istek başına bir ayar snapshot'ı paylaşır; gereksiz view başına DB sorgusunu önler. Lokasyon/referans sorguları $in ve Dictionary ile birleşir; JOIN/$lookup yoktur. Hesap token tüketimi kendi belgesinde atomiktir; ayrı mail outbox yazımı transaction gibi sunulmaz.

