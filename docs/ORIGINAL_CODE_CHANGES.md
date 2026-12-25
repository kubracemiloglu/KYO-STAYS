# Eğitim kodlarına yapılan değişiklikler

Başlangıç kaynaklarının tamamı korunacak referans kabul edildi. 145 dosyalı başlangıç arşivi ve SHA-256 manifesti artifacts/baseline altındadır; arşiv içindeki her dosya hash ile doğrulandı. Başlangıç dosyalarından hiçbiri silinmedi veya taşınmadı. Teknik proje ve mevcut namespace adları korundu.

Razor dosyalarındaki değişiklikler yalnız birkaç satırlık değildir: Reservation kabuk tekrarları ortak layout üzerinden kaldırıldı; Category/Review formları ve listeleri lokalize ve işlevsel hale getirilirken önemli ölçüde sadeleştirildi. Tablo/kart, filtre, sıralama ve CSV gibi kullanılabilir işlevler ortak JavaScript ile sürdürüldü. Statik İsveç örnekleri, sahte bildirimler ve backend karşılığı olmayan eylemler kaldırıldı. Eski CSS/SVG/ViewComponent sınıfları korunmuştur; özgün dosya içerikleri başlangıç arşivinde bulunur. Premium tasarım uygulanmadı.

MongoDB.Driver.Core 2.30.0 kaldırılması: yeni kodda ServerErrorCategory ve MongoException çift tanımından CS0433 oluştu. Kullanıcıdan ayrı onay alındı. Yalnız bu doğrudan referans kaldırıldı; Driver/Bson 3.14.1, AutoMapper 13.0.1 ve net9.0 korunmuştur.

| Mevcut dosya | Değişiklik ve gerekçe |
|---|---|
| Stayholm/appsettings.json | Hold süresi/takvim koleksiyonu ve veritabanı profilleri eklendi; mevcut bağlantı ve AirbnbDb adı korundu. |
| Stayholm/Program.cs | Mevcut DI/MVC akışına güvenlik, Localization, yeni servisler ve reconciliation worker eklendi. |
| Stayholm/Stayholm.csproj | Onaylı eski Core referansı kaldırıldı; UserSecretsId eklendi; framework yükseltilmedi. |
| Stayholm/Controllers/AdminLayoutController.cs | Eksik action, yetkilendirme, ModelState, güvenli kayıt/okuma akışı ve mevcut servis bağlantıları tamamlandı. |
| Stayholm/Controllers/CategoryController.cs | Eksik action, yetkilendirme, ModelState, güvenli kayıt/okuma akışı ve mevcut servis bağlantıları tamamlandı. |
| Stayholm/Controllers/HomeController.cs | Eksik action, yetkilendirme, ModelState, güvenli kayıt/okuma akışı ve mevcut servis bağlantıları tamamlandı. |
| Stayholm/Controllers/ReservationController.cs | Eksik action, yetkilendirme, ModelState, güvenli kayıt/okuma akışı ve mevcut servis bağlantıları tamamlandı. |
| Stayholm/Controllers/ReviewController.cs | Eksik action, yetkilendirme, ModelState, güvenli kayıt/okuma akışı ve mevcut servis bağlantıları tamamlandı. |
| Stayholm/Dtos/AppUserDtos/CreateAppUserDto.cs | Güvenli yeni Password girdisi eklendi; legacy PasswordHash girdisi kayıt için kullanılmaz. |
| Stayholm/Dtos/AppUserDtos/GetByIdAppUserDto.cs | PasswordHash sunum DTO alanından çıkarıldı; hash ekran/veri çıktısına taşınmaz. |
| Stayholm/Dtos/AppUserDtos/ResultAppUserDto.cs | PasswordHash sunum DTO alanından çıkarıldı; hash ekran/veri çıktısına taşınmaz. |
| Stayholm/Dtos/AppUserDtos/UpdateAppUserDto.cs | Güvenli yeni Password girdisi eklendi; legacy PasswordHash girdisi kayıt için kullanılmaz. |
| Stayholm/Dtos/CategoryDtos/CreateCategoryDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/CategoryDtos/GetByIdCategoryDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/CategoryDtos/ResultCategoryDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/CategoryDtos/UpdateCategoryDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/HouseDtos/CreateHouseDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/HouseDtos/GetByIdHouseDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/HouseDtos/ResultHouseDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/HouseDtos/UpdateHouseDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/ReservationDtos/CreateReservationDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/ReservationDtos/GetReservationByIdDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/ReservationDtos/ResultReservationDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/ReservationDtos/UpdateReservationDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/ReviewDtos/CreateReviewDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/ReviewDtos/ResultReviewDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Dtos/ReviewDtos/UpdateReviewDto.cs | Gereken validasyon, çeviri alanları veya kullanıcı/konaklama adları ile fiyat snapshot DTO alanları eklendi. |
| Stayholm/Entities/AppUser.cs | Mevcut alanlar silinmeden geriye uyumlu yeni alan/serileştirme ayarları eklendi; belgeler dönüştürülmedi. |
| Stayholm/Entities/Category.cs | Mevcut alanlar silinmeden geriye uyumlu yeni alan/serileştirme ayarları eklendi; belgeler dönüştürülmedi. |
| Stayholm/Entities/House.cs | Mevcut alanlar silinmeden geriye uyumlu yeni alan/serileştirme ayarları eklendi; belgeler dönüştürülmedi. |
| Stayholm/Entities/Reservation.cs | Mevcut alanlar silinmeden geriye uyumlu yeni alan/serileştirme ayarları eklendi; belgeler dönüştürülmedi. |
| Stayholm/Entities/Review.cs | Mevcut alanlar silinmeden geriye uyumlu yeni alan/serileştirme ayarları eklendi; belgeler dönüştürülmedi. |
| Stayholm/Mapping/GeneralMapping.cs | Eksik House/AppUser eşlemeleri mevcut AutoMapper profiline eklendi. |
| Stayholm/Services/Abstract/IReviewService.cs | Mevcut Review arayüzüne moderasyon metodu eklendi; interface üzerinden kullanım korundu. |
| Stayholm/Services/Concrete/AppUserService.cs | NotImplementedException gövdeleri güvenli kullanıcı CRUD ve projection ile uygulandı. |
| Stayholm/Services/Concrete/CategoryService.cs | Mevcut CRUD metotlarına doğrulama/ilişki koruması eklendi; Replace yerine alan bazlı güncelleme ile bilinmeyen eski BSON alanları korundu. |
| Stayholm/Services/Concrete/HouseService.cs | Mevcut CRUD metotlarına doğrulama/ilişki koruması eklendi; Replace yerine alan bazlı güncelleme ile bilinmeyen eski BSON alanları korundu. |
| Stayholm/Services/Concrete/ReservationService.cs | Mevcut metotlar atomik BookingService akışına bağlandı; ham silme filtresi kaldırılıp geçmiş koruyan iptal uygulandı. |
| Stayholm/Services/Concrete/ReviewService.cs | Mevcut CRUD metotlarına doğrulama/ilişki koruması eklendi; Replace yerine alan bazlı güncelleme ile bilinmeyen eski BSON alanları korundu. |
| Stayholm/Settings/DatabaseSettings.cs | Yeni koleksiyon isimlerine varsayılanlar eklendi; mevcut ayarlar korunur. |
| Stayholm/ViewComponents/ReviewViewComponents/_ReviewListComponentPartial.cs | Mevcut yorum bileşeni batch ile zenginleştirilmiş gerçek DTO listesine bağlandı. |
| Stayholm/Views/_ViewImports.cshtml | Mevcut layout/bileşen yapısında dil, gerçek bağlantılar, auth bilgisi, Kyoto/JPY ve dinamik veri akışı. |
| Stayholm/Views/AdminLayout/Index.cshtml | Mevcut layout/bileşen yapısında dil, gerçek bağlantılar, auth bilgisi, Kyoto/JPY ve dinamik veri akışı. |
| Stayholm/Views/Category/CategoryList.cshtml | Lokalize CRUD, ilişkili konaklama sayısı, yeni alanlar; filtre/kart/tablo/CSV korunarak ortak yardımcılar. |
| Stayholm/Views/Category/CreateCategory.cshtml | Lokalize CRUD, ilişkili konaklama sayısı, yeni alanlar; filtre/kart/tablo/CSV korunarak ortak yardımcılar. |
| Stayholm/Views/Home/Index.cshtml | Mevcut layout/bileşen yapısında dil, gerçek bağlantılar, auth bilgisi, Kyoto/JPY ve dinamik veri akışı. |
| Stayholm/Views/Reservation/CreateReservation.cshtml | Onaylı ortak layout geçişi; anlamlı seçimler, sunucu fiyatı, durum geçmişi ve filtreler; tekrar eden HTML/CSS kabuğu kaldırıldı. |
| Stayholm/Views/Reservation/ReservationList.cshtml | Onaylı ortak layout geçişi; anlamlı seçimler, sunucu fiyatı, durum geçmişi ve filtreler; tekrar eden HTML/CSS kabuğu kaldırıldı. |
| Stayholm/Views/Review/CreateReview.cshtml | Statik örnek veri yerine gerçek yorum bileşeni, moderasyon ve doğrulanmış konaklama formu. |
| Stayholm/Views/Review/ReviewList.cshtml | Statik örnek veri yerine gerçek yorum bileşeni, moderasyon ve doğrulanmış konaklama formu. |
| Stayholm/Views/Shared/_Layout.cshtml | Mevcut layout/bileşen yapısında dil, gerçek bağlantılar, auth bilgisi, Kyoto/JPY ve dinamik veri akışı. |
| Stayholm/Views/Shared/Components/_AdminLayoutNavbarComponentPartial/Default.cshtml | Mevcut layout/bileşen yapısında dil, gerçek bağlantılar, auth bilgisi, Kyoto/JPY ve dinamik veri akışı. |
| Stayholm/Views/Shared/Components/_AdminLayoutScriptComponentPartial/Default.cshtml | Mevcut layout/bileşen yapısında dil, gerçek bağlantılar, auth bilgisi, Kyoto/JPY ve dinamik veri akışı. |
| Stayholm/Views/Shared/Components/_AdminLayoutSidebarComponentPartial/Default.cshtml | Mevcut layout/bileşen yapısında dil, gerçek bağlantılar, auth bilgisi, Kyoto/JPY ve dinamik veri akışı. |
| Stayholm/Views/Shared/Components/_AdminLayoutStyleComponentPartial/Default.cshtml | Mevcut layout/bileşen yapısında dil, gerçek bağlantılar, auth bilgisi, Kyoto/JPY ve dinamik veri akışı. |
| Stayholm/Views/Shared/Components/_ReviewListComponentPartial/Default.cshtml | Boş görünüm gerçek DTO tablosu ve moderasyon formlarıyla tamamlandı. |
| Stayholm.sln | Aynı solution içine otomatik test projesi eklendi; uygulama projesi korundu. |

Yeni dosyalar için NEW_FILES.md; test/teslim durumu için PHASE1_REPORT.md. Git geçmişi oluşturulmadı veya değiştirilmedi.

## Faz 2 — mevcut dosyalara yapılan eklemeler

Faz 2 başlangıcındaki 232 dosyalı SHA-256/ZIP yedeği doğrulandı. Aşağıdaki değişiklikler eğitim mimarisini kaldırmadan yapıldı. Hiçbir namespace topluca yeniden adlandırılmadı; mevcut sınıflar/dosyalar silinmedi. Yeni AutoMapper profili ayrı dosyadadır.

| Mevcut dosya | Faz 2 değişikliği ve gerekçesi |
|---|---|
| README.md | Güncel Faz 2 davranışı/risk/test/öğrenme belgeleri eklendi; Faz 1 geçmişi korunur. |
| docs/API_INTEGRATIONS.md | Güncel Faz 2 davranışı/risk/test/öğrenme belgeleri eklendi; Faz 1 geçmişi korunur. |
| docs/ARCHITECTURE.md | Güncel Faz 2 davranışı/risk/test/öğrenme belgeleri eklendi; Faz 1 geçmişi korunur. |
| docs/AUTHENTICATION.md | Güncel Faz 2 davranışı/risk/test/öğrenme belgeleri eklendi; Faz 1 geçmişi korunur. |
| docs/CHANGELOG.md | Güncel Faz 2 davranışı/risk/test/öğrenme belgeleri eklendi; Faz 1 geçmişi korunur. |
| docs/DATABASE_SCHEMA.md | Güncel Faz 2 davranışı/risk/test/öğrenme belgeleri eklendi; Faz 1 geçmişi korunur. |
| docs/LEARNING_GUIDE_TR.md | Güncel Faz 2 davranışı/risk/test/öğrenme belgeleri eklendi; Faz 1 geçmişi korunur. |
| docs/LOCALIZATION.md | Güncel Faz 2 davranışı/risk/test/öğrenme belgeleri eklendi; Faz 1 geçmişi korunur. |
| docs/PROJECT_OVERVIEW.md | Güncel Faz 2 davranışı/risk/test/öğrenme belgeleri eklendi; Faz 1 geçmişi korunur. |
| docs/SECURITY.md | Güncel Faz 2 davranışı/risk/test/öğrenme belgeleri eklendi; Faz 1 geçmişi korunur. |
| docs/TESTING.md | Güncel Faz 2 davranışı/risk/test/öğrenme belgeleri eklendi; Faz 1 geçmişi korunur. |
| Stayholm/appsettings.Example.json | PhaseTwo token süreleri, güvenli link kökü ve yeni koleksiyon öneki eklendi; mevcut DB/URI korundu. |
| Stayholm/appsettings.json | PhaseTwo token süreleri, güvenli link kökü ve yeni koleksiyon öneki eklendi; mevcut DB/URI korundu. |
| Stayholm/Program.cs | Yeni servis/options/rate limit/localized binding kayıtları ve cookie stamp doğrulaması eklendi. |
| Stayholm/Controllers/AccountController.cs | Mevcut Login/Logout korunarak partial üyelik action dosyası ve security_stamp claim'i eklendi. |
| Stayholm/Controllers/HouseController.cs | Yeni yönetilen bölge/olanak seçimleri; eski manuel alanlar kaldırılmadı. |
| Stayholm/Controllers/ReviewController.cs | Admin onayı görülen ReviewVersion ile koşullandırıldı; eski ekranın yeni içeriği yayınlaması engellendi. |
| Stayholm/Dtos/HouseDtos/CreateHouseDto.cs | Mevcut alanlar korunarak DistrictId ve AmenityIds eklendi. |
| Stayholm/Dtos/HouseDtos/GetByIdHouseDto.cs | Mevcut alanlar korunarak DistrictId ve AmenityIds eklendi. |
| Stayholm/Dtos/HouseDtos/ResultHouseDto.cs | Mevcut alanlar korunarak DistrictId ve AmenityIds eklendi. |
| Stayholm/Dtos/HouseDtos/UpdateHouseDto.cs | Mevcut alanlar korunarak DistrictId ve AmenityIds eklendi. |
| Stayholm/Dtos/ReviewDtos/ResultReviewDto.cs | Kullanıcı/Admin ortak sürüm kontrolü için ReviewVersion eklendi. |
| Stayholm/Entities/AppUser.cs | Hesap token'ları, stamp, kilit, tercihler ve karşılaştırma alanları geriye uyumlu eklendi. |
| Stayholm/Entities/House.cs | DistrictId ve AmenityIds eklendi; District/Amenities metinleri tutuldu. |
| Stayholm/Entities/Review.cs | ReviewVersion eklendi; mevcut yorum alanları korunur. |
| Stayholm/Infrastructure/OperationExceptionFilter.cs | Özel kayıtlar için NotFound/AccessDenied doğru HTTP kodlarıyla ve lokalize yanıtla verilir. |
| Stayholm/Resources/SharedResource.en-US.resx | Yeni üyelik/modül/hata metinleri üç dil ve nötr fallback kaynağına eklendi. |
| Stayholm/Resources/SharedResource.ja-JP.resx | Yeni üyelik/modül/hata metinleri üç dil ve nötr fallback kaynağına eklendi. |
| Stayholm/Resources/SharedResource.resx | Yeni üyelik/modül/hata metinleri üç dil ve nötr fallback kaynağına eklendi. |
| Stayholm/Resources/SharedResource.tr-TR.resx | Yeni üyelik/modül/hata metinleri üç dil ve nötr fallback kaynağına eklendi. |
| Stayholm/Services/Abstract/IReviewService.cs | Mevcut moderasyon metodu korunup sürümlü moderasyon metodu eklendi. |
| Stayholm/Services/Concrete/AccountService.cs | Kilit, doğrulama gereksinimi, stamp/projection ve kritik W1+journal yazmaları eklendi. |
| Stayholm/Services/Concrete/BookingService.cs | Mevcut atomik algoritma korunup projeksiyonla beraber idempotent in-app bildirim eklendi. |
| Stayholm/Services/Concrete/CancellationService.cs | Sahiplik akışı korunup iptal/iade bildirimleri eklendi. |
| Stayholm/Services/Concrete/HouseService.cs | İsteğe bağlı yeni seçenek ve ID referanslarının kaydı eklendi; eski constructor çağrıları desteklenir. |
| Stayholm/Services/Concrete/PhaseOneServiceExtensions.cs | Yeni House referans doğrulamaları ve CAS yorum moderasyonu; mevcut CRUD kaldırılmadı. |
| Stayholm/Views/_ViewImports.cshtml | Mevcut layout/action bağlantılarına yeni modül navigasyonu, güvenli formlar ve sürüm alanları eklendi. |
| Stayholm/Views/Account/Login.cshtml | Mevcut layout/action bağlantılarına yeni modül navigasyonu, güvenli formlar ve sürüm alanları eklendi. |
| Stayholm/Views/Explore/Details.cshtml | Mevcut layout/action bağlantılarına yeni modül navigasyonu, güvenli formlar ve sürüm alanları eklendi. |
| Stayholm/Views/House/_HouseFields.cshtml | Mevcut layout/action bağlantılarına yeni modül navigasyonu, güvenli formlar ve sürüm alanları eklendi. |
| Stayholm/Views/Shared/_Layout.cshtml | Mevcut layout/action bağlantılarına yeni modül navigasyonu, güvenli formlar ve sürüm alanları eklendi. |
| Stayholm/Views/Shared/Components/_AdminLayoutSidebarComponentPartial/Default.cshtml | Mevcut layout/action bağlantılarına yeni modül navigasyonu, güvenli formlar ve sürüm alanları eklendi. |
| Stayholm/Views/Shared/Components/_ReviewListComponentPartial/Default.cshtml | Mevcut layout/action bağlantılarına yeni modül navigasyonu, güvenli formlar ve sürüm alanları eklendi. |
| Stayholm/wwwroot/css/phase1.css | Mevcut CSS'e küçük işlevsel form/navigasyon kuralları eklendi; premium tasarım yapılmadı. |
| Stayholm.Tests/HttpWorkflowTests.cs | 46 testin davranışı korunarak yeni koleksiyonlar için fixture prefix environment ayarı eklendi. |

Kesin yeni/değişen dosya listesi PHASE2_FILES.md içindedir. .csproj hash'i değişmedi; framework/paket yükseltmesi yoktur.

## Faz 3
Program.cs yalnızca --seed-kyoto seçeneğiyle web sunucusunu başlatmadan veri yükler. Views/Shared/_Layout.cshtml üç dilde demo ve temsili fotoğraf açıklamasını gösterir. Eğitim servisleri ve paketler korunmuştur.

## Faz 4
- Shared/_Layout, Home/Index ve Privacy, Shared/Error, Explore/Index ve Details, Pages/Index, Member/Favorites ve Comparison görsel hiyerarşi, mobil kullanım ve demo bilgilendirmesi için düzenlendi.
- AdminLayout/Index, stil ve navbar ViewComponent görünümleri, Dashboard/Index, Reservation/ReservationList ve House/HouseList tema, grafik, rozet ve tablo düzeni için değişti.
- Yeni StayPhoto yardımcı sınıfı ve Shared/_WardMap sadece sunum katmanında çalışır. Controller, servis, veri modeli ve MongoDB ayarları korunmuştur.

## Faz 5
Program.cs servis kaydı, istek kotası ve SMTP worker için genişletildi. Stayholm.csproj ClosedXML ve MailKit ekler. NotificationService yalnız yeni rezervasyon bildiriminde e-posta tercihini denetler. QueuedEmailService içindeki eski SMTP açıklaması kaldırıldı. Home, Explore, Pages, Member, Reservation, Shared ve admin sidebar Razor görünümleri servis bağlantılarını ve HANA arayüzünü sunar. SharedResource çevirileri kuyruk ve teslimat durumunu ayırır. Controller, DTO, Entity ve MongoDB ayarları tasarım gerekçesiyle değiştirilmedi.

## Faz 6
Shared/_Layout, AdminLayout/Index ve _AdminLayoutStyleComponentPartial ortak motion.css ve motion.js dosyalarını yükler. sakura.js görsel geçişlerini, galeri ve grafik davranışını yönetir. hana.js işlem bekleme durumu, yenilenen fiyatlar ve hava durumu yükleme göstergesi için güncellendi. Sunucu iş kuralları, kalıcı testler ve veritabanı yapılandırması değişmedi.

## Faz 7

- AppUser, Category, House, Reservation ve Review entity sınıflarında, bunların 20 DTO’sunda ve DatabaseSettings içinde null kabul etmeyen metin ve listelere boş başlangıç değeri verildi. ReviewService, yeni yorum kimliğini MongoDB karşılaştırmasından önce oluşturuyor. Mevcut belgeler dönüştürülmedi.
- IReviewService tekrar eden using satırından, ReviewController kullanılmayan bağımlılıktan arındırıldı. CancellationController içindeki metot adı MVC Request çakışmasını kaldıracak şekilde değişti. Dış eylem adı korundu. AdminLayoutController doğrudan çağrıldığında Dashboard’a yönleniyor.
- AccountService ve MembershipService güvenlik damgasını eşzamanlı değişikliklere karşı denetliyor. Yönetici güvenlik değişiklikleri eski bağlantıları ve oturumları iptal ediyor. Program.cs yönlendiren adresi gizliyor ve token içeren isteklerde önbelleği engelliyor. Account/ResetPassword tokenı POST adresinde tekrarlamıyor.
- BookingService ve NotificationService takvim uzlaştırmasında 500 kayıtlık gruplarla sürüm ve bildirim kimliklerini okuyor. Eksik veya geride olanlar onarılıyor. Tutma kaydı olmadan onay denemesi boş takvim oluşturmuyor. HouseService silme korumasında yapılandırılan takvim koleksiyonunu kullanıyor.
- MemberService, ResultReservationDto, MemberController ve Member/Trip mevcut yorumun düzenlenmesini sağlıyor. Reservation/ReservationList son durumlarda boş işlem formunu kaldırıyor. sakura.js ana sayfa geçişini sahneyle sınırlıyor. sakura-admin.css erişilebilirlik etiketlerini kaydırılabilir tablo içinde tutuyor.
- MembershipSecurityTests, MongoWorkflowTests, MemberPrivacyTests, PhaseFiveTests, CatalogEngagementTests, HttpWorkflowTests ve PhaseTwoHttpTests regresyonları ve test izolasyonunu kapsıyor. Kök .gitignore yerel çalışma verilerini dışarıda tutuyor.
