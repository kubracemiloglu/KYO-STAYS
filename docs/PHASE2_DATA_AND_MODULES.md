# Faz 2 modülleri ve veri modeli

## Üyelik ve özel kayıtlar
- Member/Index: gerçek kişisel sayaçlar.
- Member/Trips: tüm/yaklaşan/geçmiş/iptal filtreleri; 20 kayıtlık sayfalama.
- Member/Trip: yalnız kayıt sahibine ait ayrıntı ve iptal/yorum bağlantıları.
- Profile, Preferences, ChangeEmail, Security: kullanıcı ID'si formdan değil claim'den alınır.
- Favorites: _id = UserId:HouseId. Aynı favori paralel isteklerle çoğalmaz. Kullanıcı ve zaman index'i vardır.
- ComparisonHouseIds: AppUser içindeki seçki. Array'in dördüncü elemanının yokluğunu şart koşan atomik AddToSet en fazla dört öğeye izin verir. Fiyat, kapasite, oda/banyo, olanak ve onaylı yorum ortalamaları gerçek kayıtlardır.
- Reviews: sahiplik, Completed rezervasyon ve tek yorum kontrolleri. Kullanıcı düzenlemesi Pending'e döner. User ve Admin aynı ReviewVersion'ı kullandığı için eski Admin formu yeni kullanıcı içeriğini onaylayamaz.
- Cancellations/Refunds: rezervasyon sahibinin ID listesi üzerinden ayrı $in sorguları. Başkasının talebi/iadesi görünmez. Gerçek para hareketi yoktur.
- Notifications: owner filtresiyle okuma ve okundu işareti; idempotent olaylar ve üç dilde özel Admin mesajları.

Private trip ayrıntısında mümkünse atomik takvim snapshot'ı kullanılır; Reservations gecikmeli projeksiyonunun sınırı korunur. İptal talebi mevcut ICancellationService üzerinden admin=false ile gider.

## İçerik modülleri
ICatalogService/CatalogService ortak CRUD altyapısı kullanır; her modül gerçekten ayrı entity ve koleksiyondur. AutoMapper eşlemeleri PhaseTwoMapping'tedir. Controller'dan serbest koleksiyon adı kabul edilmez; CatalogModules allowlist'i kullanılır.

| Modül | Entity / koleksiyon |
|---|---|
| Kyoto bölgeleri | District / Districts |
| Olanaklar | Amenity / Amenities |
| Turistik noktalar | Attraction / Attractions |
| Seyahat rehberi | TravelGuide / TravelGuides |
| FAQ | FAQ / FAQs |
| Site ayarları | SiteSetting / SiteSettings |
| Site içerikleri | SiteContent / SiteContents |

Başlık/gövde çevirileri, aktiflik, sıra, görsel URL'si ve Version desteklenir. Koordinatlar yalnız geçerli enlem/boylam aralığı ve çift alan kontrolünden geçer; gerçek yer doğrulaması ve zengin Kyoto içeriği Faz 3'tedir. HTML gövdesi çalıştırılmaz; Razor metin olarak encode eder.

District.Kind OfficialWard veya TouristArea'dır. Turistik alanın isteğe bağlı birincil ParentDistrictId'si ve birden çok WardIds referansı olabilir. WardIds yalnız aktif resmî idari bölgelere işaret eder. Turistik alanı resmî idari bölgeyle aynı kavram saymaz. House.DistrictId/AmenityIds yeni referans alanlarıdır; mevcut District ve Amenities metinleri korunur.

Silme öncesi bölge/olanak ilişkileri kontrol edilir. Bu kontroller MongoDB foreign key veya çok belgeli transaction garantisi değildir. Eş zamanlı çapraz belge Admin düzenlemelerinde referans tutarlılığının daha ileri korunması ayrı tasarım konusudur.

## Site ayarlarının gerçek etkisi
PublicBaseUrl veya güvenlik sırları SiteSettings'e konulmaz. İzin verilen ayarlar SiteTitle, ContactEmail, SupportPhone, DefaultCheckIn/Out, NewsletterNotice, ReservationNotice'dır.
- SiteTitle ortak kullanıcı layout'undaki title'ı etkiler; KYO STAYS marka adı korunur.
- İletişim e-postası/telefonu Contact sayfasında görünür.
- Giriş/çıkış saatleri konaklama ayrıntısında bilgi olarak gösterilir; gecelik tarih algoritmasını değiştirmez.
- Newsletter/rezervasyon açıklamaları ilgili public ekranlarda görünür.
- PortalSettingsService istek başına bir snapshot alır; kültüre göre Bodies çevirisi veya Value fallback'i kullanır.

## İletişim, abonelik ve aktivite
ContactMessages güvenli formdan kaydedilir. Admin Read/Reviewed/Archived durumları ve yanıt kuyruğu vardır. Yanıt ReplyPreparing → ReplyQueued olur; ReplyQueued gönderildi demek değildir. Sürüm kontrolü eski formdan yanıt hazırlanmasını engeller; tekrar kuyruğa almada operation anahtarı çoğalmayı önler.

NewsletterSubscribers normalize e-posta hash'ini _id kullanır; Pending → Active yalnız token ile olur. Abonelikten ayrılma token'ı da süreli ve tek kullanımlıdır. Admin aboneliği durdurabilir; kullanıcıyı doğrulamasız Active yapacak düğme yoktur.

ActivityLogs Admin ekranında sorgulanabilir. Güvenlik olayları ayrıca kaydedilir; kullanıcı yalnız kendi güvenlik olaylarını görür. Aktör isimleri batch sorgu ve Dictionary ile birleştirilir. Parola/token veya form gövdesi loglanmaz. Güvenlik audit yazımı best-effort'tur; WORM/forensik eksiksizlik garantisi verilmez.

## Konfigürasyon ve sınırlar
PhaseTwo.CollectionPrefix varsayılan boş; gerçek veritabanı AirbnbDb'dir. Testler aynı sunucudaki StayholmTestDb'de rastgele prefix'ler kullanır. Var olan koleksiyonlar yeniden adlandırılmaz.
İçerik/ileti/outbox listeleri 30, aktiviteler/bildirimler 50 kayıtlık sayfalar kullanır. Kişisel favori/yorum listeleri 200, iptal paneli son 500 rezervasyonla sınırlıdır. Bölge/olanak seçim listelerinde ilk 30 kayıt yüklenir; hedef demo sayıları bu sınır içindedir. Daha büyük veri setinde bu seçiciler ve kişisel listeler için ek sayfalama/arama Faz 7 performans kontrolüne alınmalıdır.

