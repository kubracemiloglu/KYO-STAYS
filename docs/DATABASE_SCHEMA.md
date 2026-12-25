# MongoDB şeması
## Mevcut koleksiyonlar
- Categories: ObjectId _id, CategoryName, CategoryIcon, IsActive; ek alanlar ImageUrl, SortOrder, LocalizedNames.
- Houses: ObjectId _id, CategoryId referansı, mevcut fiyat/kapasite/olanak/galeri alanları; ek PublicationStatus, LocalizedTitles, LocalizedDescriptions.
- AppUsers: ObjectId _id, profil alanları, PasswordHash, Role; ek LastLoginDate. Hash yalnız authentication servisinde okunur.
- Reviews: ObjectId _id, HouseId/AppUserId/ReservationId; ek AdminReply, IsVerifiedStay.
- Reservations: ObjectId _id, kullanıcı/konaklama referansları ve tarihler; ek PricePerNight, Currency, ReservationCode, StatusHistory, ProjectionRevision.

## Yeni koleksiyonlar
- BookingCalendars: _id=HouseId, Version, Entries. Hold ve rezervasyon snapshot'ı aynı atomik belgede.
- Cancellations: _id=ReservationId; talep, gerekçe, karar ve durum geçmişi.
- Refunds: _id=CancellationId; tutar, Pending/Simulated/Rejected.
- ActivityLogs: işlemin adı, aktör ID'si ve UTC zaman.

Para alanları decimal'dır; mevcut Driver 3.x yeni decimal alanları Decimal128 olarak serileştirir. Tarihler giriş/çıkış için DateOnly BSON ayarıyla gün olarak saklanır; olaylar UTC'dir. Eski belgeleri dönüştüren migration çalıştırılmamıştır. BsonIgnoreExtraElements bilinmeyen eski alanların okunmasını sağlar; CRUD güncellemelerinde $set kullanılarak bu alanlar korunur.

## Salt okunur başlangıç denetimi
2026-12-24: MongoDB 9.0.9, Standalone. AirbnbDb Categories=1, diğer dört koleksiyon=0. Kategoride _id ObjectId; ad/ikon String; aktiflik Boolean. _id index'i görüldü. Denetim örneklemesi en fazla 50 belge/koleksiyondur; daha büyük veri seti için tam şema analizi değildir.

## Indexler
DatabaseIndexes açık başlatma komutunda çalışır. AppUser e-posta unique, House aktiflik/kategori/fiyat, Reservation konaklama/durum/tarih ve kullanıcı/tarih, Review konaklama/durum indexleri içerir. E-posta ve rezervasyon başına yorum unique indexleri ilgili ilk yazmadan önce de doğrulanır. BookingCalendar _id index'i atomik house anahtarıdır. Ana veritabanı düşürülmez.


## Faz 2 ekleri
AppUser'a SecurityStamp, RequiresEmailConfirmation, üç ayrı AccountToken alanı, PendingEmail, LastTokenRequestUtc, FailedLoginCount/LockoutEndUtc, MemberPreferences ve ComparisonHouseIds eklendi. Eski belgelere toplu migration yapılmadı; eski stamp için boş değer uyumluluğu korunur.

Review.ReviewVersion hem kullanıcı edit hem Admin moderasyonu içindir. House.DistrictId ve AmenityIds mevcut metin alanlarını kaldırmadan eklenir.

Yeni koleksiyonlar: Favorites, Notifications, EmailOutbox, Districts, Amenities, Attractions, TravelGuides, FAQs, ContactMessages, NewsletterSubscribers, SiteSettings, SiteContents. PhaseTwo.CollectionPrefix tüm yeni koleksiyonlar için isteğe bağlı ortam/test önekidir. Mevcut beş koleksiyonun adları korunur.

District OfficialWard/TouristArea ayrımı, isteğe bağlı birincil ParentDistrictId ve çoklu WardIds içerir. Tek turistik alan birden fazla resmî idari bölgeye referans verebilir. Kod koordinat aralığını doğrular; gerçek Kyoto verisi Faz 3'te doğrulanacak.

Favorites deterministik pair _id ve owner/tarih index'i kullanır. SiteSettings/SiteContents key unique index'i; EmailOutbox ExpiresUtc TTL index'i ilgili yazmalarda oluşturulur. Başka koleksiyonun index'i veya kayıtları silinmez.

