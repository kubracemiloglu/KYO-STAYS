# Türkçe öğrenme rehberi — Faz 1

Bu rehber uygulanan özellikleri planlanan Faz 5 özelliklerinden açıkça ayırır. Örnekler kavramsaldır; gerçek sınıflar belirtilmiştir.

## MongoDB ID ilişkileri ve N+1
**Nedir?** MongoDB'de HouseId gibi alanlar başka belgeyi işaret eden uygulama referanslarıdır. SQL foreign key değildir.

**Neden?** Eğitim entity'lerini koruyup anlamlı kullanıcı/konaklama adları göstermek için kullanıldı.

**Nasıl çalışır?** Distinct ID listesi çıkarılır, $in ile toplu sorgulanır, sonuçlar Dictionary ile DTO'ya eklenir. Her satır için yeni DB çağrısı yapılmaz.

**Projede nerede?** Services/Concrete/PhaseOneQueryService.cs; Dtos/ReservationDtos/ResultReservationDto.cs

**Önemli örnek:** users.ToDictionary(x => x.AppUserId, x => x.Name); ardından dictionary.GetValueOrDefault(id).

**Alternatifler:** Embedded belge; $lookup (bu projede yasak); her satırda sorgu (N+1 nedeniyle tercih edilmez).

**Hocam ne sorabilir?** 100 rezervasyon için kaç sorgu gerekir?

**Nasıl cevaplarım?** Rezervasyon sorgusuna ek iki batch sorgu yeterlidir. Satır sayısıyla sorgu sayısını büyütmeyiz. Dictionary bellek içi eşleştirme yapar.

## DTO Projection ve LINQ
**Nedir?** DTO, ekranın ihtiyaç duyduğu veriyi taşıyan sınıftır. Projection yalnız gerekli alanları veritabanından seçer. LINQ bellek içi veya sağlayıcı üzerinden sorgu ifadesidir.

**Neden?** PasswordHash'in ekrana taşınmasını engellemek ve veri transferini azaltmak için.

**Nasıl çalışır?** Mongo Find().Project(...) sunucuda alan seçer. ToListAsync sonrasında LINQ GroupBy/ToDictionary uygulama belleğinde çalışır. Bu iki aşama karıştırılmamalıdır.

**Projede nerede?** PhaseOneQueryService.UserNames; AppUserService.SafeProjection; GeneralMapping.cs

**Önemli örnek:** Find(filter).Project(x => new { x.AppUserId, x.Name, x.Surname }).ToListAsync().

**Alternatifler:** Tüm belgeyi çekip sonradan alan silmek gereksiz ve hash taşınması açısından risklidir. AutoMapper nesne eşler; her kullanım sunucu projection'ı değildir.

**Hocam ne sorabilir?** AutoMapper kullanınca DB'den yalnız DTO alanları mı gelir?

**Nasıl cevaplarım?** Hayır. Mevcut CRUD'da önce entity çekilip Map yapılır. Daha az alan için Mongo Project açıkça kullanılmalıdır.

## Localization ve kültür
**Nedir?** Localization arayüz metinlerini kültüre göre kaynak dosyalarından seçmektir. CurrentCulture sayı/tarih, CurrentUICulture metin seçiminde kullanılır.

**Neden?** tr-TR, en-US ve ja-JP için aynı controller/view yapısını kullanmak için.

**Nasıl çalışır?** RequestLocalization cookie/başlık üzerinden kültürü belirler. IStringLocalizer anahtarı .resx'ten bulur. Dinamik içerik dictionary'sinde eksik çeviri eski alana döner.

**Projede nerede?** Program.cs; Resources/SharedResource.*.resx; CultureController.cs; Infrastructure/LocalizedText.cs

**Önemli örnek:** T[\"Pending\"] görünür çeviridir; MongoDB'deki durum sabiti Pending olarak kalır.

**Alternatifler:** Her dil için view kopyalamak bakımı zorlaştırır. Veritabanı çeviri tablosu içerik için uygundur; sabit arayüz için .resx kullanıldı.

**Hocam ne sorabilir?** Dil değişince rezervasyonun para birimi değişir mi?

**Nasıl cevaplarım?** Hayır. Kültür gösterim biçimini değiştirir; temel para birimi JPY ve ¥ işareti sabit kalır.

## Rezervasyon çakışma algoritması
**Nedir?** İki tarih aralığının ortak gecesi olup olmadığını belirleyen iş kuralıdır.

**Neden?** Aynı gün çıkış ve yeni girişe izin verirken çift rezervasyonu önlemek için.

**Nasıl çalışır?** Aralık [giriş, çıkış) biçimindedir. newIn < oldOut ve newOut > oldIn ise çakışır. Cancelled ve süresi dolan hold hariç tutulur.

**Projede nerede?** Infrastructure/BookingRules.cs; BookingService.cs; BookingRulesTests.cs

**Önemli örnek:** 1–3 Nisan ve 3–5 Nisan çakışmaz. 1–4 ve 2–3 Nisan çakışır.

**Alternatifler:** Tarihleri iki uç dahil saymak gereksiz çakışma üretir. Sadece giriş tarihini kıyaslamak iç içe aralıkları kaçırır.

**Hocam ne sorabilir?** Çıkış tarihi neden dahil değil?

**Nasıl cevaplarım?** Konuk çıkış gününün gecesini kullanmaz. Böylece oda aynı gün yeni konuğa verilebilir.

## Eş zamanlılık, CAS ve transaction
**Nedir?** Concurrency aynı kaynağa eş zamanlı isteklerdir. Compare-and-swap (CAS) okunan sürüm değişmediyse yazmayı kabul eder. Transaction birden fazla işlemi birlikte commit eder.

**Neden?** Standalone MongoDB'de çok belgeli transaction kullanmadan, bir konaklamanın takvimini tek atomik belgede korumak için.

**Nasıl çalışır?** Version=N okunur; yalnız Version=N filtresiyle yeni Entries ve Version=N+1 yazılır. Yarışta bir istek kazanır; diğeri yeniden okur. Hold ve rezervasyon snapshot'ı aynı belgede değişir.

**Projede nerede?** BookingService.ReadAsync/SaveAsync/HoldAsync; BookingCalendar; MongoWorkflowTests

**Önemli örnek:** ReplaceOne(x => x.HouseId == id && x.Version == oldVersion, updated). ModifiedCount=0 ise tekrar kontrol gerekir.

**Alternatifler:** C# lock yalnız aynı process'i korur. Replica set transaction seçeneği kullanıcı tarafından iptal edildi. Sorgu ardından kontrolsüz Insert yeterli değildir.

**Hocam ne sorabilir?** Transaction olmadan iki koleksiyonu atomik güncellediniz mi?

**Nasıl cevaplarım?** Hayır. Atomiklik takvim belgesindedir. Reservations ayrı projeksiyondur ve kısa süre gecikebilir. Bu sınır açıkça belgelenmiştir.

## Idempotency, hold ve projeksiyon kurtarma
**Nedir?** İdempotent işlem aynı istek tekrarlandığında ikinci bir iş sonucu üretmez. Hold süreli yer ayırır; Pending yönetici onayı bekleyen gerçek rezervasyondur.

**Neden?** Çift tıklama, ağ timeout'u ve uygulama kapanmasında rezervasyon çoğalmasını önlemek için.

**Nasıl çalışır?** Aynı kullanıcı/hold token'ı aynı snapshot ID'sini döndürür. Takvimden Reservations'a aktarım revision kontrollüdür. Worker eksik aktarımı tekrarlar. Refund ID'si iptal ID'sinden deterministiktir.

**Projede nerede?** BookingService.CommitAsync/ProjectAsync/ReconcileAsync; BookingReconciliationWorker; CancellationService

**Önemli örnek:** ProjectionRevision yalnız daha küçük sürümü günceller; eski Pending aktarımı yeni Cancelled durumunu ezemez.

**Alternatifler:** TTL yalnız temizlik içindir ve anında çalışmaz. HTTP timeout'u mutasyonun kesin başarısız olduğu anlamına gelmez.

**Hocam ne sorabilir?** 15 dakika sonra Pending otomatik boşa çıkar mı?

**Nasıl cevaplarım?** Hayır. Süre yalnız commit edilmemiş hold için geçerlidir. Pending ayrı yönetici onayı akışıdır.

## Authentication ve parola hashing
**Nedir?** Authentication kullanıcının kimliğini doğrular. Hashing parolayı geri çözülebilir metin yerine tek yönlü doğrulama verisi olarak saklar.

**Neden?** Mevcut AppUser ile güvenli giriş oluşturmak için.

**Nasıl çalışır?** PasswordHasher tuz/sürüm/iş faktörü bilgisini içeren hash üretir. VerifyHashedPassword girişte doğrular. Gerekirse yeniden hash yapılır. Başarılı girişte imzalı/korumalı cookie oluşturulur.

**Projede nerede?** AccountService.cs; AccountController.cs; Program.cs; AUTHENTICATION.md

**Önemli örnek:** hasher.HashPassword(user, password); hasher.VerifyHashedPassword(user, storedHash, input).

**Alternatifler:** Düz metin, Base64 veya kendi hash algoritmasını yazmak uygun değildir. Tam ASP.NET Identity alternatif olabilir; mevcut mimari bu fazda korundu.

**Hocam ne sorabilir?** PasswordHash alanını Result DTO'dan neden çıkardınız?

**Nasıl cevaplarım?** Hash bile hassas doğrulama verisidir; liste ekranının ihtiyacı yoktur. Projection ile DB'den de gereksiz okunmaz.

## Authorization, CSRF ve IDOR
**Nedir?** Authorization hangi işlemin yapılabileceğini belirler. CSRF başka sayfanın mevcut cookie ile istek göndermesidir. IDOR başkasının kayıt ID'siyle verilere erişmektir.

**Neden?** Admin sayfalarını ve rezervasyon sahipliğini korumak için.

**Nasıl çalışır?** Admin rol niteliği, global antiforgery, ModelState ve kullanıcı ID'sinin cookie claim'inden alınması birlikte çalışır. Public Hold istemcinin AppUserId'sini kullanmaz. Commit token+owner eşleştirir.

**Projede nerede?** Program.cs; ExploreController.cs; ValidObjectIdAttribute.cs; HttpWorkflowTests.cs

**Önemli örnek:** [Authorize(Roles=\"Admin\")] ve AutoValidateAntiforgeryTokenAttribute. Logout da POST'tur.

**Alternatifler:** Butonu gizlemek güvenlik sağlamaz. ObjectId biçiminin doğru olması kayıt sahibinin yetkili olduğu anlamına gelmez.

**Hocam ne sorabilir?** Başka kullanıcının ID'sini gönderirsem ne olur?

**Nasıl cevaplarım?** Kullanıcı akışında ID sunucuda claim'den belirlenir; hold başka kullanıcıya aitse commit reddedilir. Yönetici akışı ayrıca rol ile korunur.

## Indexing ve benzersizlik
**Nedir?** Index sorgu alanları için erişim yapısıdır. Unique index eş zamanlı isteklerde de benzersizliği DB düzeyinde korur.

**Neden?** E-posta çoğalmasını, aynı rezervasyona birden fazla yorumu ve yavaş ilişkili aramaları önlemek için.

**Nasıl çalışır?** E-posta küçük harfe normalize edilir; unique index oluşturulur. Ön kontrol kullanıcı dostu hata içindir; asıl yarış garantisi DB index'idir. Compound index sırası sorgu ihtiyacına göre seçilir.

**Projede nerede?** DatabaseIndexes.cs; AccountService.SaveAsync; ReviewService.CreateReviewAsync; MongoWorkflowTests

**Önemli örnek:** Email_unique ve Reservation_review_unique. Takvim _id=HouseId index'i belge yaratma yarışını da korur.

**Alternatifler:** Sadece önce e-posta var mı diye sorgulamak yeterli değildir. Her alana index yazma maliyetini artırır.

**Hocam ne sorabilir?** İki istek aynı anda e-postayı boş bulursa ne olur?

**Nasıl cevaplarım?** Insert'lerden biri unique index nedeniyle reddedilir. Uygulama bu hatayı kontrollü mesajla gösterir.

## REST API ve HttpClientFactory
**Nedir?** REST, HTTP kaynak/işlem sözleşmeleridir. HttpClientFactory istemci ömrü, bağlantı yönetimi ve merkezi ayarlar sağlar.

**Neden?** Rezervasyon Quote endpoint'inde HTTP/JSON ayrımını öğrenmek ve sonraki harici servis fazına hazırlık için.

**Nasıl çalışır?** Quote GET yalnız okur; mutasyonlar POST ve antiforgery kullanır. JSON fiyatı gösterim içindir; kayıtta fiyat tekrar sunucuda hesaplanır.

**Projede nerede?** ReservationController.Quote; wwwroot/js/phase1-booking.js. Harici HttpClientFactory entegrasyonu henüz Faz 5 planıdır.

**Önemli örnek:** fetch('/Reservation/Quote?...') JSON toplamı gösterir; istemci TotalPrice'ı kayıt için yetkili yapmaz.

**Alternatifler:** Her çağrıda yeni HttpClient oluşturmak bağlantı sorunları doğurabilir. Harici API bu fazda eklenmiş gibi sunulmaz.

**Hocam ne sorabilir?** Tarayıcıda görülen fiyatı değiştirmek rezervasyon tutarını değiştirir mi?

**Nasıl cevaplarım?** Hayır. Hold/BookingService gerçek House fiyatını okur ve snapshot tutarı hesaplar.

## Gemini API ve Function Calling — planlanan
**Nedir?** Gemini dil modeli API'sidir. Function calling modelin belirlenmiş araç adı ve yapılandırılmış parametre önermesidir.

**Neden?** Doğal dil isteğini güvenli konaklama arama filtrelerine çevirmek için Faz 5'te planlandı.

**Nasıl çalışır?** Model JSON/araç parametresi üretir; backend şema, bütçe, tarih ve yetki kontrollerini yapar; izin verilen salt okunur servis çalışır. Gerçek kayıtlar sonuç kartına dönüşür.

**Projede nerede?** Henüz çalışan Gemini servisi yoktur. AI_INTEGRATION.md ve API_INTEGRATIONS.md planı içerir.

**Önemli örnek:** Örnek kavram: search_stays(guests, minPrice, maxPrice). Ham MongoDB sorgusu ve rezervasyon mutasyon aracı modele verilmez.

**Alternatifler:** Serbest metinden regex ile her şeyi ayıklamak kırılgandır. Modele sınırsız DB erişimi vermek uygun değildir.

**Hocam ne sorabilir?** Model uygun olmayan bir tool çağrısı veya uydurma fiyat verirse ne olur?

**Nasıl cevaplarım?** Backend izin verilmeyen çağrıyı reddeder; kart/fiyat yalnız gerçek sorgu sonuçlarından oluşturulur. Model çıktısı güvenilir talimat sayılmaz.

## MongoDB kurulumu ve bağlantı kararı
Mevcut MongoDB 9.0.9 Windows servisi Standalone olarak korunmuştur. Replica set kurulumu, servis yeniden başlatma veya port değişikliği yapılmamıştır. Bağlantı mongodb://localhost:27017; veritabanı adı konfigürasyondandır. SQL benzeri transaction eklenmedi; tek belge atomikliği seçildi. AirbnbDb yedeği artifacts/database-backup altında BSON, index ve orijinal mongod.cfg dosyasıyla alınmıştır. Bu klasörü Git'e göndermeyin.

## Test sonuçlarını okuma
Build kodun derlenebildiğini gösterir; iş akışının doğru olduğunu tek başına göstermez. Unit test saf kuralı; Mongo entegrasyonu gerçek atomik davranışı; HTTP test cookie, antiforgery ve model binding'i; manuel görsel kontrol yerleşimi doğrular. TRX kanıtı artifacts/test-results altındadır. Başarısız bir ara test düzeltildiğinde eski hata gizlenmez; TESTING.md'de anlatılır.



# Faz 2 — üyelik, kullanıcı paneli ve yönetim genişletmeleri

Bu bölüm Faz 2'de eklenen çalışan altyapıyı açıklar. SMTP teslimatı Faz 5'tedir; manuel kabul kontrolleri Faz 7'ye bırakılmıştır.

## Güvenli ve tek kullanımlık hesap token'ı
**Teknoloji nedir?** Token, belirli bir güvenlik işlemini onaylayan rastgele, süreli bir değerdir. Parola değildir.

**Neden kullanıldı?** E-posta doğrulama, reset ve e-posta değişikliği bağlantılarını başkasının üretememesi ve tekrar kullanamaması için.

**Nasıl çalışır?** 32 rastgele byte Base64Url olur. DB'de ham değer yerine hash, UTC bitişi ve üretim stamp'i saklanır. Her amaç ayrı alandadır. GET yalnız form gösterir; tüketme POST'tur.

**Hangi dosyalarda?** MemberSecurity.cs; AccountToken; MembershipService.ConfirmAsync/ResetPasswordAsync; AccountMembershipActions.cs

**Önemli örnek:** Filtre: UserId + IsActive + Token.Hash + ExpiresUtc > now + SecurityStamp. Aynı UpdateOne token'ı temizler ve hedef değişikliği yapar.

**Alternatifler:** Düz token saklama sızıntıda kullanım riski doğurur. Sadece imzalı bir token üretmek DB'de tüketim takibi yoksa tek kullanımlılık sağlamaz.

**Hocam ne sorabilir?** Paralel iki reset isteğini nasıl engelledin?

**Nasıl cevaplarım?** Token temizliği ve parola/stamp değişimi aynı kullanıcı belgesinde koşullu atomik yazmadır. İkinci istek artık aynı token'ı eşleştiremez. Testte bir kazanan vardır.

## SecurityStamp ve cookie geçersizleştirme
**Teknoloji nedir?** SecurityStamp hesabın geçerli oturum kuşağını temsil eden rastgele bir işarettir.

**Neden kullanıldı?** Parola değişince veya tüm oturumlardan çıkınca diğer cihazlardaki eski cookie'leri de reddetmek için.

**Nasıl çalışır?** Girişte stamp claim'e konur. Her istekte DB'deki aktiflik, rol ve stamp kontrol edilir. Fark varsa principal reddedilir.

**Hangi dosyalarda?** Program.cs OnValidatePrincipal; AccountController.Login; MembershipService.RevokeSessionsAsync; PhaseTwoHttpTests

**Önemli örnek:** Cookie içindeki stamp eskiyse tarayıcı hâlâ cookie taşısa bile özel sayfaya erişemez.

**Alternatifler:** Sadece mevcut tarayıcıdaki cookie'yi silmek diğer oturumları kapatmaz. Çok uzun cache rol/pasiflik kontrolünü geciktirebilir.

**Hocam ne sorabilir?** Tüm cihazların cookie dosyalarını gerçekten sildin mi?

**Nasıl cevaplarım?** Hayır. Sunucu tarafında hepsini geçersiz kıldım. Bir sonraki istekte DB kontrolü eski stamp'i reddeder.

## Şifreli outbox ve SMTP ayrımı
**Teknoloji nedir?** Outbox gönderilecek işin kalıcı bekleme kaydıdır. SMTP taşıma katmanıdır.

**Neden kullanıldı?** Bu fazda gerçek e-posta gönderilmeden güvenli ve test edilebilir altyapı sağlamak için.

**Nasıl çalışır?** Envelope JSON'a çevrilip Data Protection ile şifrelenir. Admin yalnız metadata görür. Status AwaitingTransport'tur. TTL süresi dolan şifreli içeriği temizler.

**Hangi dosyalarda?** IEmailService; QueuedEmailService; EmailOutbox; MembershipSecurityTests.RealOutboxEncryptsSecretsAndIsIdempotent

**Önemli örnek:** QueueAsync sonucu AwaitingTransport; Sent/Delivered değildir. Contact yanıtının operation anahtarı tekrar kuyruk kaydını çoğaltmaz.

**Alternatifler:** SMTP'yi controller içinde çağırmak hata/kota/yeniden deneme sorunlarını UI'ya bağlar. Token'ı loga yazan sahte mailer uygun değildir.

**Hocam ne sorabilir?** Kuyruk kaydı varsa kullanıcı e-postayı aldı mı?

**Nasıl cevaplarım?** Hayır. Kalıcılık ve teslimat ayrı şeylerdir. Faz 5 taşıma worker'ı ve gerçek teslimat kontrolleri gerektirir.

## Kayıt sahipliği, DTO sınırı ve overposting
**Teknoloji nedir?** IDOR, başka bir kayıt ID'siyle yetkisiz erişimdir. Overposting, formda görünmeyen yetkili alanları da gönderme girişimidir.

**Neden kullanıldı?** Kişisel rezervasyon, yorum, favori, iade ve profilleri korumak için.

**Nasıl çalışır?** Owner formdan alınmaz, claim'den gelir. Sorgu owner koşulunu içerir. RegisterDto rol/doğrulandı alanı taşımaz. Profil servisi bu alanları yazmaz.

**Hangi dosyalarda?** MemberController; MemberService; ProfileDto/RegisterDto; MemberPrivacyTests; PhaseTwoHttpTests

**Önemli örnek:** Trip ID doğru olsa bile AppUserId eşleşmiyorsa NotFound; MarkRead filtresi NotificationId ve owner'ı birlikte kullanır.

**Alternatifler:** Gizli input güvenlik sınırı değildir. Bir butonu gizlemek veya ObjectId biçimini doğrulamak yetki kontrolü yerine geçmez.

**Hocam ne sorabilir?** Formdan Role=Admin ve AppUserId=başkası gönderirsem?

**Nasıl cevaplarım?** Model/servis o alanları kullanıcı profilinde yazmaz; owner claim'den alınır. HTTP testi rolün Customer kaldığını ve diğer profilin değişmediğini doğrular.

## Benzersiz favori ve atomik karşılaştırma sınırı
**Teknoloji nedir?** Deterministik anahtar aynı iş kaynağını aynı kimliğe bağlar. Koşullu array güncellemesi kapasiteyi DB'de korur.

**Neden kullanıldı?** Çift tıklama/paralel isteklerde favori çoğalmaması ve dört karşılaştırma sınırının aşılmaması için.

**Nasıl çalışır?** Favorite _id=owner:house. Upsert idempotenttir. ComparisonHouseIds için dördüncü elemanın yokluğu şartıyla AddToSet yapılır.

**Hangi dosyalarda?** MemberService.SetFavoriteAsync/SetComparisonAsync; MemberPrivacyTests

**Önemli örnek:** 20 paralel favori isteği tek kayıt; 8 farklı konaklamanın paralel karşılaştırma isteğinde en fazla 4 öğe.

**Alternatifler:** Önce Count sonra koşulsuz Add yapmak yarışta sınırı aşabilir. Process-local lock farklı sunucuları korumaz.

**Hocam ne sorabilir?** Aynı konaklamayı iki kez eklersem sınırdan iki yer gider mi?

**Nasıl cevaplarım?** Hayır. AddToSet tekrarları eklemez; favorite anahtarı da aynıdır.

## İçerik modüllerinde ortak altyapı ve referanslar
**Teknoloji nedir?** Ortak DTO/CRUD uygulaması tekrar eden kodu paylaşır; farklı domain modelleri ayrı koleksiyonlarda kalır.

**Neden kullanıldı?** Yedi ek modülü mevcut interface/service/AutoMapper düzenine uygun eklemek için.

**Nasıl çalışır?** CatalogModules sabit allowlist'tir. Tür seçimi typed Mongo koleksiyonu ve PhaseTwoMapping ile yapılır. Title/Body çevirileri fallback kullanır. District resmî idari bölge ve turistik alanı ayırır; WardIds birden fazla resmî alanı referanslayabilir.

**Hangi dosyalarda?** CatalogEntities.cs; CatalogService; CatalogModules; PhaseTwoMapping; CatalogEngagementTests

**Önemli örnek:** Bir turistik alan Ward A ve Ward B ile ilişkilendirilebilir; resmî idari bölge turistik alanla aynı kayıt türü sayılmaz.

**Alternatifler:** Her ekranda aynı CRUD'u kopyalamak bakım yüküdür. Client'tan sınırsız collectionName kabul etmek güvenli değildir.

**Hocam ne sorabilir?** SQL JOIN veya $lookup var mı?

**Nasıl cevaplarım?** Hayır. Ayrı filtre/$in sorguları, projection ve Dictionary kullanılır. Referans kontrolü foreign key/transaction garantisi değildir.

## Yorum moderasyonunda optimistic concurrency
**Teknoloji nedir?** Optimistic concurrency yazma sırasında beklenen sürümü eşleştirerek eski ekranların yeni veriyi ezmesini engeller.

**Neden kullanıldı?** Kullanıcı yorumunu düzenlerken Admin'in eski metne bakarak yeni içeriği yanlışlıkla yayınlamaması için.

**Nasıl çalışır?** Her edit/moderasyon ReviewVersion artırır. Kullanıcı düzenlemesi Pending yapar ve eski yanıtı temizler. Admin formu da okuduğu version'ı gönderir; tutmazsa işlem reddedilir.

**Hangi dosyalarda?** PhaseOneServiceExtensions.ModerateVersionedAsync; ReviewController; MemberService.SaveReviewAsync; StaleAdminApprovalCannotPublishNewMemberContent testi

**Önemli örnek:** Admin version 0 görür, kullanıcı edit ile version 1 yapar. Admin'in 0 ile onayı başarısızdır; yeni metin Pending kalır.

**Alternatifler:** Son yazan kazansın yaklaşımı içerik moderasyonunda uygun değildir. Tek belge CAS için replica set gerekmez.

**Hocam ne sorabilir?** Bu bir transaction mı?

**Nasıl cevaplarım?** Hayır. Aynı yorum belgesindeki koşullu atomik güncellemedir; DB sürüm şartını yazmayla birlikte kontrol eder.

## Üç dilde model binding ve doğrulama
**Teknoloji nedir?** Model binding metni sayıya/tarihe dönüştürür; DataAnnotations iş alanı doğrulamasını yapar. Bunların hata üretim yolları ayrıdır.

**Neden kullanıldı?** Sadece butonları değil, geçersiz sayı/alan hatalarını da seçilen dilde göstermek için.

**Nasıl çalışır?** LocalizedBindingMessages MVC mesaj sağlayıcılarını IStringLocalizer ile ayarlar. Display metadata DTO alan adlarını kaynaklardan seçer. Denenen hassas değer hata metnine kopyalanmaz.

**Hangi dosyalarda?** LocalizedBindingMessages.cs; Program.cs; Resources; LocalizationTests

**Önemli örnek:** Geçersiz Latitude için alan etiketi ve hata cümlesi kültüre göre değişir; konum değeri doğrulama hatası coğrafi doğruluk kanıtı değildir.

**Alternatifler:** Yalnız AddViewLocalization kullanmak model binding hatalarını yerelleştirmez. Her dil için controller kopyalamak gerekmez.

**Hocam ne sorabilir?** Japonca arayüzde neden İngilizce sayı hatası çıkabilir?

**Nasıl cevaplarım?** Varsayılan binding mesajları ayrı sağlayıcıdandır. Bu fazda onu da yerelleştirdim; kaynak anahtarları bütün dillerde test edilir.

## Newsletter onayı ve işlem kayıtları
**Teknoloji nedir?** Double opt-in, adrese gönderilen bağlantı tüketilmeden aboneliği aktif saymamaktır. Audit iş ve güvenlik olayının kaydıdır.

**Neden kullanıldı?** Yanlış adresle abonelik oluşturmayı sınırlamak ve gerçek işlemleri izleyebilmek için.

**Nasıl çalışır?** Açık consent gerekir; Pending → Active token ile; unsubscribe token'ı ayrı, süreli ve tek kullanımlıdır. ActivityLogs işlem/aktör/UTC tutar; hassas form içeriği yazılmaz. Kullanıcı güvenlik geçmişi owner ile filtrelenir.

**Hangi dosyalarda?** EngagementService; ActivityLogFilter; MembershipService.Audit; MemberService.SecurityEventsAsync

**Önemli örnek:** MarketingConsent tercihi tek başına newsletter aboneliği yaratmaz. Admin aboneliği durdurabilir; doğrulamasız Active düğmesi yoktur.

**Alternatifler:** Adres girildi diye aktif abone saymak yanlış olur. DB hatasında audit eksiksizmiş gibi raporlanmaz.

**Hocam ne sorabilir?** Audit kaydın yasal olarak değiştirilemez kayıt mıdır?

**Nasıl cevaplarım?** Hayır. Bu uygulamada best-effort işlem/güvenlik logudur; WORM veya forensik tamlık garantisi verilmez.

## Güncel doğrulama
Faz 1'in 46 testi korundu; 41 yeni test ile toplam 87 test geçti. Kritik kullanıcı/abonelik yazmaları W1+journal kullanır. MongoDB Standalone, mevcut port ve AirbnbDb değişmedi. Testler yalnız StayholmTestDb'deki rastgele prefix'li koleksiyonlarda çalışır. Paket/framework yükseltmesi yapılmadı. Kapsamlı manuel kontroller ve gerçek e-posta teslimatı henüz gerçekleştirilmedi.


## Faz 4 · Görsel katman
Razor, DashboardModel verilerini JSON metnine çevirip HTML özniteliğine güvenli biçimde kodlar. Tarayıcı sakura.js içinde bu metni okur ve Chart.js ile çizer. Sayılar aynı tablolarda da görünür. Grafikler açılmazsa canvas üzerindeki data-values değerini ve tarayıcı konsolunu inceleyin.

StayPhoto.Url liste için küçük WebP, galeri için geniş WebP seçer. MongoDB eski JPEG adresini korur. sakura.css merkezi renk ve yazı tipi değişkenlerini, sakura-admin.css koyu tema karşılıklarını içerir. Harita yerel GeoJSON sınırlarından sadeleştirilmiş SVG yolları kullanır. Bölge seçimi Explore üzerindeki District filtresini çalıştırır.

## Faz 5 · HANA neden doğrudan MongoDB sorgusu yazmıyor?

Gemini doğal dildeki soruyu Intent nesnesine çevirir. Örneğin iki kişi, gecelik en çok 12.000 JPY ve iki gece için önce tarih, bütçe ve kapasite aralıkları doğrulanır. Concierge sadece yayınlanmış kategori ve bölge adlarını kabul eder. SearchAsync çakışan takvimleri eler. Kart tutarı, MongoDB gecelik fiyatının gece sayısıyla çarpımıdır. Modelin kendi fiyatı veya HTML çıktısı ekrana girmez. Function Calling yaklaşımında model bir fonksiyon çağrısı önerirdi. Burada yapılandırılmış JSON tercih edildiği için çağrılabilecek yazma aracı yoktur. Kullanıcının rezervasyonu ayrıca mevcut Hold işlemiyle doğrulanır.

### Geçmiş ve eş zamanlı düzenleme
HanaHistory sorguları kullanıcı kimliğini oturumdan alır. Save işlemi hem Owner hem Version eşleşmesini bekler. Aynı plan iki sekmede değiştiğinde ilk güncelleme sürümü artırır ve eski istek 409 alır. Planın düzenlenmiş metni tekrar modele gönderilmez. Harita ilk önerinin bölgelerine bağlıdır.

### REST ve önbellek
TravelData sabit adreslere GET gönderir. IMemoryCache başarısız istekleri de kısa süre tutar. Bir dış servis kesilirse arama ve JPY tutarı kullanılabilir. Leaflet yerel idari sınırları harita koordinatlarına dönüştürür. Gerçek koordinatı olmayan ilanın konumu uydurulmaz.

### SMTP ve belgeler
Delivery.Once tek bir FindOneAndUpdate ile bekleyen kaydı sahiplenir. Data Protection ile açılan içerik MailKit üzerinden TLS ile iletilir. SmtpAccepted sunucunun kabulünü ifade eder. Teslimat belirsizse DeliveryReview oluşur. Süreç çökerse Sending durumundaki kaydı yeniden göndermeden önce sağlayıcı günlüğünü inceleyin. Yeni rezervasyon bildirimi ilk oluşturulduğunda aktif, e-postası doğrulanmış ve izin vermiş üyeye kuyruk kaydı açılır. Bildirim ve kuyruk farklı belgelerdir, aradaki kesintide mesaj kaçabilir.

ClosedXML bir çalışma kitabına tipli hücreler yazar. Formül benzeri kullanıcı metni metin olarak kalır. Documents.Pdf kullanıcı metnini HTML kodlar ve ağ kaynağı içermeyen yerel bir belgeyi Chrome ile yazdırır. Geçici profil ayrı tutulur ve işlem sonunda temizlenir. İki eş zamanlı işlem sınırı sunucunun kaynak kullanımını azaltır.

## Faz 6 · Hareket ve geri bildirim

IntersectionObserver, karta yaklaşılınca yalnız bir defa çalışır. İlk durum görünür olduğu için gözlemci yüklenmezse içerik kaybolmaz. Web Animations API ile aynı anda görünen kartlar kısa aralıklarla açılır. requestAnimationFrame kaydırma olaylarını tarayıcının çizim hızında birleştirir. Mobilde paralaksın hareket mesafesi sıfırdır.

Hero değişiminde Image.decode fotoğrafın çizime hazır olmasını bekler. Sıra numarası, eski isteğin son tıklamayı geçersiz kılmasını engeller. Filtrelerde AbortController önceki isteği iptal eder. Sonuçta mevcut MVC sayfasının yalnız ilgili HTML parçaları kullanılır. Ağ hatasında normal GET devreye girer.

prefers-reduced-motion CSS geçişlerini ve JS efektlerini sınırlar. Üç dilde KPI sayaçları bitince sunucunun ürettiği özgün metin geri yüklenir. HANA bekleme durumu istek boyunca sürer. Rezervasyon başarısı yalnız sunucunun BookingSuccess görünümünde gösterilir.
