<p align="center">
  <img src="Stayholm/wwwroot/brand/mon.svg" width="72" height="72" alt="KYO STAYS sakura amblemi">
</p>
<h1 align="center">KYO STAYS</h1>
<p align="center"><em>Where Every Stay Blooms.</em></p>
<p align="center">
  <img src="https://img.shields.io/badge/ASP.NET_Core_MVC-9.0-54283E?style=flat-square" alt="ASP.NET Core MVC 9.0">
  <img src="https://img.shields.io/badge/MongoDB-Standalone-36594E?style=flat-square" alt="MongoDB Standalone">
  <img src="https://img.shields.io/badge/HANA_AI-Gemini-80334F?style=flat-square" alt="HANA AI ve Google Gemini">
  <img src="https://img.shields.io/badge/Leaflet-OpenStreetMap-36594E?style=flat-square" alt="Leaflet ve OpenStreetMap">
  <img src="https://img.shields.io/badge/xUnit-111_test-54283E?style=flat-square" alt="xUnit ile 111 test">
</p>

<img src="docs/screenshots/01-hero-spring-tr-desktop.webp" alt="Kyoto’da ilkbahar — pagoda manzarası üzerinde kategori, tarih ve misafir seçimi" width="100%">

# ASP.NET Core MVC ve MongoDB ile KYO STAYS

**Geliştirici:** Kübra Nur Cemiloğlu

KYO STAYS, Kyoto’da konaklama arayan bir ziyaretçinin bölge seçmesinden rezervasyon sonrası yorum yazmasına kadar geçen süreci ve bu sürecin yönetim tarafını aynı uygulamada ele alan bir eğitim ve portföy projesidir.

[Özellikler](#özellikler) · [Ekran görüntüleri](#ekran-görüntüleri) · [Kurulum](#kurulum) · [Doğrulama](#doğrulama) · [Proje yapısı](#proje-yapısı)

## Proje Hakkında

Projeyi **M&Y Yazılım Eğitim Akademi 12. Dönem Akşam Grubu** kapsamında verilen **Proje 03 — Stayholm / MongoDB Konaklama ve Rezervasyon Yönetim Sistemi** case çalışmasını temel alarak geliştirdim. Eğitimde oluşturduğum MVC uygulamasının çözüm ve proje adını `Stayholm` olarak korudum. Kullanıcıların gördüğü marka ise **KYO STAYS**.

Çalışmanın çıkış noktası, ilanların, rezervasyonların ve değerlendirmelerin MongoDB üzerinden yönetildiği dinamik bir ziyaretçi sitesi ile yönetim paneli oluşturmaktı. Kyoto konseptiyle bu yapıya üç dilde şehir rehberi, kişisel seyahat planları ve HANA AI desteği ekledim. Örneğin ziyaretçi, rehberde bir bölgeyi inceleyip aynı bölgedeki konaklamaları arayabilir, seçeneklerini karşılaştırabilir ve seçtiği evin takviminden tarih aralığını kontrol edebilir.

**Sakura Luxury** tasarımında Kyoto sokaklarının ve geleneksel evlerin fotoğraflarını, kırık beyaz zeminleri, bordo ve sakura tonlarını bir araya getirdim. Ziyaretçi ekranlarında Cormorant Garamond ile geniş başlıklar, yönetim ekranlarında ise Manrope ile okunaklı tablolar ve sayısal göstergeler kullandım.

> Uygulama yerel ortamda çalıştırılmak üzere hazırlanmıştır. İlanlar, kullanıcılar, konaklama yorumları ve rezervasyonlar demo verisidir. Fotoğraflar temsilidir. Kart bilgisi toplanmaz, ödeme veya para iadesi gerçekleştirilmez.

## Kullanılan Teknolojiler

| Alan | Teknolojiler |
|---|---|
| Sunucu ve görünüm katmanı | C#, ASP.NET Core MVC, Razor, ViewComponent, Partial View, Tag Helper |
| Veri erişimi | MongoDB Standalone, MongoDB.Driver, BSON, LINQ |
| Uygulama servisleri | Dependency Injection, AutoMapper, Options, HttpClient, IMemoryCache, BackgroundService |
| Kimlik ve güvenlik | Cookie Authentication, ASP.NET Core Identity PasswordHasher, Data Protection, Anti-forgery, Rate Limiting |
| Arayüz | HTML, CSS, JavaScript, Bootstrap, jQuery Validation, SVG, WebP |
| Etkileşim ve veri görselleştirme | Web Animations API, Intersection Observer, Chart.js, Leaflet |
| Yapay zekâ | Google Gemini API, JSON şeması ile yapılandırılmış çıktı |
| Seyahat verileri | Open-Meteo, Frankfurter, OpenStreetMap, Geoshape |
| E-posta ve belgeler | MailKit, MimeKit, SMTP, ClosedXML, başsız Google Chrome |
| Doğrulama | xUnit, Microsoft.NET.Test.Sdk, HTTP ve MongoDB entegrasyon testleri, Playwright ile Chrome kontrolleri |

## Mimari ve Kullanılan Yaklaşımlar

Bir konaklama aramasında veri aşağıdaki yolu izler.

```text
Tarayıcı → ExploreController → IPhaseOneQueryService → MongoDB
                                    ↓
                          DTO ve HouseListModel
                                    ↓
                      Razor → _Residence → HTML
```

- **MVC ve Service Layer** — Controller sınıfları HTTP isteğini, model doğrulamasını ve görünüm seçimini yönetir. Fiyat, müsaitlik, iptal ve yorum kuralları servislerde ve ilgili kural sınıflarında uygulanır. Ortak yönetim bileşenleri ViewComponent, tekrar kullanılan görünüm parçaları Partial View olarak düzenlenmiştir.
- **DTO ve AutoMapper** — Oluşturma, güncelleme, listeleme ve detay işlemleri farklı veri modelleri kullanır. Örneğin kullanıcı listeleme ve detay DTO’ları parola özetini içermez.
- **Dependency Injection** — Servisler arayüzleri üzerinden alınır. Yapılandırma Options ile okunur. Testlerde saat, e-posta taşıyıcısı ve HTTP yanıtları kontrollü olarak değiştirilebilir.
- **MongoDB ilişkileri** — Belgeler kullanıcı, konaklama ve kategori kimliklerini saklar. Liste ekranlarında tekrar eden kimlikler ayıklanır, ilgili kayıtlar `$in` ile topluca okunur ve sözlük üzerinden eşleştirilir. Böylece her satır için ayrı bir sorgu çalıştırmadan, SQL JOIN veya MongoDB `$lookup` kullanmadan ilişkili adlar gösterilir.
- **Eşzamanlı rezervasyon** — Her evin takvimi tek bir belgede tutulur. Servis, okuduğu sürüm hâlâ geçerliyse belgeyi ev kimliği ve sürüm koşuluyla atomik olarak değiştirir. Araya başka bir istek girmişse takvimi yeniden okuyup çakışmayı tekrar değerlendirir. Bu yaklaşım MongoDB Standalone üzerinde çalışır.
- **Tutarlılık** — Takvim kaydı ile listeleme için kullanılan rezervasyon belgesi ayrı yazılır. Arka plan görevi sürümleri ve bildirim kimliklerini topluca karşılaştırarak eksik veya geride kalan kayıtları onarır. Ayrıntılar [rezervasyon algoritmasında](docs/RESERVATION_ALGORITHM.md) yer alır.
- **Yetkilendirme ve kullanıcı izolasyonu** — Oturum kimliği, rol, hesap aktifliği ve güvenlik damgası kontrol edilir. Üyeye özel sorgular oturumdaki kullanıcı kimliğiyle sınırlandırılır. Veri değiştiren MVC formlarında anti-forgery denetimi, sunucu tarafında model ve iş kuralı doğrulaması uygulanır.
- **Dil ve dış servisler** — Arayüz metinleri kaynak dosyalarından, çok dilli içerikler belge içindeki dil sözlüklerinden gelir. Hava durumu ve kur verileri bellekte süreli olarak saklanır. HTTP istemcileri zaman aşımı ve hata durumlarını ayrı değerlendirir.

## Kullanılan Framework ve Kütüphane Sürümleri

Sürümler [uygulama projesi](Stayholm/Stayholm.csproj), [test projesi](Stayholm.Tests/Stayholm.Tests.csproj) ve [yerel arayüz dosyaları](Stayholm/wwwroot/) üzerinden doğrulandı.

| Bileşen | Sürüm |
|---|---|
| .NET / ASP.NET Core MVC | 9.0 (`net9.0`) |
| MongoDB.Bson / MongoDB.Driver | 3.14.1 |
| AutoMapper | 13.0.1 |
| ClosedXML | 0.105.1 |
| MailKit | 5.2.0 |
| Bootstrap | 5.3.3 |
| jQuery | 3.7.1 |
| jQuery Validation | 1.21.0 |
| jQuery Validation Unobtrusive | 4.0.0 |
| Chart.js | 4.4.9 |
| Leaflet | 1.9.4 |
| Microsoft.NET.Test.Sdk | 17.8.0 |
| xUnit / xunit.runner.visualstudio | 2.5.3 |

[Yerel geliştirme ortamında](docs/PHASE1_REPORT.md) MongoDB Server 9.0.9 Standalone kullanıldı. Bu değer sunucunun sürümüdür. Proje dosyaları MongoDB sunucusunun sürümünü sabitlemez.

## Özellikler

### Konaklama ve keşif sistemi

- İlan başlığı, kategori, bölge, gecelik fiyat aralığı, misafir sayısı ve tarihler üzerinden arama yapılabilir.
- Sonuçlar sayfalanır. İlan kartları konum, kapasite, fiyat ve varsa değerlendirme bilgilerini gösterir.
- Detay sayfasında galeri, açıklama, olanaklar, müsaitlik takvimi ve onaylı yorumlar bir aradadır. Kullanıcı seçtiği ilanı favorilerine veya karşılaştırma listesine ekleyebilir.

### Rezervasyon yönetimi

Giriş günü konaklamaya dahildir, çıkış günü hariçtir. Örneğin 10–12 Nisan iki gecedir. Aynı ev için 12 Nisan’da yeni bir konaklama başlayabilir. Tarih değerlendirmesinde Kyoto’nun yerel saati kullanılır.

1. Kullanıcı tarihleri ve kişi sayısını seçer. Sunucu kapasiteyi, tarihleri ve müsaitliği kontrol eder.
2. Uygun aralık varsayılan olarak **15 dakika** tutulur. Süre `Reservation:HoldMinutes` ile ayarlanabilir. Bu geçici tutma, yönetici onayı bekleyen rezervasyondan ayrıdır.
3. Sunucu gece sayısı ile gecelik fiyatı çarpar. İşlem anındaki fiyat ve toplam tutar kayda alınır.
4. Kullanıcı özeti onayladığında rezervasyon `Pending` durumunda oluşturulur. İptal edilen kayıtlar takvimi engellemez.

| Durum | Anlamı |
|---|---|
| `Pending` | Yönetici kararı bekleniyor |
| `Confirmed` | Konaklama onaylandı |
| `Completed` | Konaklama tamamlandı |
| `Cancelled` | Rezervasyon iptal edildi |

İptal talebi, yönetici kararı ve simüle iade durumu ayrı izlenir. Durum geçmişi rezervasyon detayında görüntülenebilir.

### Üyelik ve hesap güvenliği

Kayıt, giriş, e-posta doğrulama, doğrulama bağlantısını yeniden isteme, parola sıfırlama ve e-posta değiştirme akışları bulunur. Parolalar mevcut `AppUser` modeli üzerinde `PasswordHasher<AppUser>` ile özetlenir. Süreli ve tek kullanımlık doğrulama kodlarının özetleri saklanır. Başarısız giriş denemeleri sınırlandırılır. Kullanıcı tüm oturumlarını sonlandırabilir.

### Kullanıcı paneli

Üye, yaklaşan ve geçmiş seyahatlerini inceleyebilir, rezervasyon belgesini indirebilir ve iptal talebini takip edebilir. Favorilerden seçilen evlerin fiyatları, kapasiteleri, oda bilgileri ve olanakları yan yana karşılaştırılabilir. Tamamlanmış konaklama için yorum yazılabilir. Düzenlenen yorum yeniden moderasyona girer. Profil, dil, para birimi, iletişim tercihleri ve bildirimler aynı panelden yönetilir.

### HANA AI ve Gemini entegrasyonu

HANA, Türkçe, İngilizce ve Japonca seyahat sorularını işler. Örneğin *“Kyoto’da iki kişi için gecelik 25.000 yenin altında bir ryokan arıyorum.”* isteğini Gemini yapılandırılmış arama koşullarına dönüştürür. Uygulama bu koşulları doğrular ve öneri kartlarını kendi veri servislerinden oluşturur.

- Bütçe, tarih, kapasite, bölge, kategori ve olanak koşulları değerlendirilir. Tarih belirtilmediyse kesin müsaitlik sözü verilmez.
- Fiyat, ilan kimliği ve görsel MongoDB’deki kayıtlardan alınır. Modelin doğrudan veritabanı erişimi veya rezervasyon, ödeme ve yönetim yetkisi yoktur.
- Seyahat süresi, ilgi alanları ve tempoya göre günlük rota hazırlanabilir. Kültür, ulaşım ve mevsim önerileri sunulur. Üyeler konuşmayı sürdürebilir, planı düzenleyebilir, kaydedebilir ve PDF olarak indirebilir.
- HANA bağımsız sayfadan ve açılır sohbet panelinden kullanılabilir. Model erişimi yapılandırılmadığında arayüz bunu belirtir. İstek sınırı ve zaman aşımı uygulanır.

### Kyoto seyahat rehberi

Ziyaretçi bölgeleri, turistik noktaları, seyahat yazılarını, örnek rotaları ve sık sorulan soruları inceleyebilir. Yönetim panelinde bu içeriklerin görünürlüğü ve dil karşılıkları düzenlenebilir. İlçe haritası üzerinden seçilen bölgeyle ilan araması başlatılabilir.

### Harita, hava durumu ve döviz kuru

Leaflet ve OpenStreetMap üzerinde Kyoto ilçe sınırları ve koordinatı bulunan turistik noktalar gösterilir. İlanlara doğrulanmamış adresler atanmaz. Open-Meteo sıcaklık, yağış ve rüzgâr bilgilerini sağlar. Frankfurter verisiyle JPY tutarlarının TRY, USD ve EUR karşılıkları yaklaşık olarak gösterilir. Hava durumu 20 dakika, kur verisi 120 dakika önbellekte tutulur. Rezervasyon hesabı JPY üzerinden yapılır.

### PDF ve Excel çıktıları

Rezervasyon ve seyahat planı belgeleri başsız Chrome ile PDF olarak oluşturulur. Yönetici, rezervasyon listesini ClosedXML ile oluşturulan gerçek bir `.xlsx` dosyasına aktarabilir. Desteklenen tablolarda görünür satırlar ayrıca CSV olarak dışa aktarılabilir.

### Yönetim paneli

| Alan | Yönetilebilen işlemler |
|---|---|
| Dashboard | Tarih aralığı, rezervasyon tutarı, doluluk, ortalama puan, aylık hareket ve durum dağılımı |
| Konaklama | Kategori, ilan, görsel, kapasite, fiyat, olanak ve yayın durumu |
| Operasyon | Rezervasyon oluşturma, durum değişikliği, doluluk takvimi, iptal ve simüle iade |
| Üyeler ve yorumlar | Kullanıcı rolleri, hesap aktifliği, yorum moderasyonu ve yönetici yanıtları |
| İçerik | Bölgeler, turistik noktalar, seyahat rehberleri, site içerikleri, SSS ve site ayarları |
| İletişim | İletişim mesajları, bülten abonelikleri, uygulama içi bildirimler ve e-posta kuyruğu |
| Sistem | Aktivite kayıtları ve HANA yapılandırma durumu |

### Çoklu dil desteği

Türkçe (`tr-TR`), İngilizce (`en-US`) ve Japonca (`ja-JP`) için arayüz kaynakları bulunur. Kullanıcı dil seçimini değiştirebilir. İlan ve rehber içeriklerinde ilgili dilde metin mevcutsa o karşılık gösterilir.

### Responsive tasarım

Masaüstünde geniş galeri ve yan rezervasyon formu, mobilde kaydırılabilir fotoğraflar ve açılır filtreler kullanılır. Karşılaştırma tabloları kendi alanında kaydırılır. Yönetim panelinde daraltılabilir menü, açık ve koyu temalar bulunur.

### Animasyonlar ve mikro etkileşimler

Mevsime göre değişen vurgu renkleri, sakura yaprakları, ana görsel geçişleri ve kaydırmayla görünür olan içerikler kullanılır. Favori, arama, rezervasyon ve sohbet işlemleri kullanıcıya durum geri bildirimi verir. Yönetim panelinde sayaçlar ve grafikler hareketlidir. Hareketi azaltma tercihi `prefers-reduced-motion` ile dikkate alınır.

## Ekran Görüntüleri

Görüntüler çalışan uygulamadan, örnek kayıtlarla alındı. Masaüstü görselleri 1920 × 1080, tablet görselleri 1024 × 1366, mobil görseller 390 × 844 pikseldir. **HANA sohbetlerindeki yanıtlar ve seyahat planları bu görsel seti için simüle edilmiştir.** Canlı Gemini doğrulaması ayrıca [Doğrulama](#doğrulama) bölümünde açıklanmıştır.

### Kyoto’da ilkbahar

[Kapaktaki Türkçe ana sayfa görüntüsünü tam boyutta açın.](docs/screenshots/01-hero-spring-tr-desktop.webp)

### Konaklama detayı

<img src="docs/screenshots/08-stay-details-tr-desktop.webp" alt="Konaklamanın konumu, adı ve çoklu fotoğraf galerisi — Türkçe, masaüstü" width="100%">

### Kyoto şehir haritası

<img src="docs/screenshots/15-leaflet-attractions-en-desktop.webp" alt="OpenStreetMap üzerinde Leaflet ile çizilmiş ilçe sınırları — İngilizce, masaüstü" width="100%">

### HANA ile konaklama arama (simülasyon)

<img src="docs/screenshots/31-hana-simulated-stays-tr-desktop.webp" alt="İki kişi için örnek ilan kartları içeren simüle edilmiş sohbet — Türkçe, masaüstü" width="100%">

### Koyu temada yönetim

<img src="docs/screenshots/42-dark-dashboard-en-desktop.webp" alt="Koyu zemin üzerinde performans göstergeleri ve Chart.js grafikleri — İngilizce, masaüstü" width="100%">

<details>
<summary><strong>Ana sayfa ve mevsimler</strong> · 5 görsel</summary>

#### Yaz görünümü

<img src="docs/screenshots/01-hero-summer-en-desktop.webp" alt="Yaz renkleriyle ana görsel ve konaklama arama alanı — İngilizce, masaüstü" width="100%">

#### Sonbahar görünümü

<img src="docs/screenshots/01-hero-autumn-ja-desktop.webp" alt="Sonbahar vurgularıyla Japonca ana sayfa — Japonca, masaüstü" width="100%">

#### Kış görünümü

<img src="docs/screenshots/01-hero-winter-en-desktop.webp" alt="Kış paletiyle Kyoto manzarası ve hızlı arama — İngilizce, masaüstü" width="100%">

#### Konaklama koleksiyonu

<img src="docs/screenshots/02-home-collection-en-desktop.webp" alt="Öne çıkan evlerin fotoğrafları ve gecelik fiyatları — İngilizce, masaüstü" width="100%">

#### Ana sayfadan şehir rehberine

<img src="docs/screenshots/03-home-kyoto-footer-en-desktop.webp" alt="Kyoto rehberi, HANA ve alt gezinme bağlantıları — İngilizce, masaüstü" width="100%">

</details>

<details>
<summary><strong>İlanlar, arama ve galeri</strong> · 9 görsel</summary>

#### Konaklama keşfi

<img src="docs/screenshots/04-explore-tr-desktop.webp" alt="Kyoto ilanlarını daraltmak için kullanılan arama alanları — Türkçe, masaüstü" width="100%">

#### İlan kartları

<img src="docs/screenshots/05-residences-tr-desktop.webp" alt="Konum, kapasite ve fiyat bilgilerinin fotoğraflarla sunumu — Türkçe, masaüstü" width="100%">

#### İlçeden konaklama seçimi

<img src="docs/screenshots/06-ward-map-tr-desktop.webp" alt="Arama ekranında açılan etkileşimli Kyoto ilçe haritası — Türkçe, masaüstü" width="100%">

#### Bütçe ve kapasite filtreleri

<img src="docs/screenshots/07-search-filters-tr-desktop.webp" alt="İki misafir ve belirli bir fiyat aralığıyla arama — Türkçe, masaüstü" width="100%">

#### Tam ekran galeri

<img src="docs/screenshots/09-gallery-tr-desktop.webp" alt="Büyütülmüş konaklama fotoğrafı ve geçiş kontrolleri — Türkçe, masaüstü" width="100%">

#### Müsaitlik takvimi

<img src="docs/screenshots/10-calendar-tr-desktop.webp" alt="Giriş ve çıkış günleri için aylık tarih seçici — Türkçe, masaüstü" width="100%">

#### Misafir değerlendirmeleri

<img src="docs/screenshots/11-reviews-tr-desktop.webp" alt="Konaklama detayındaki onaylanmış yorumlar — Türkçe, masaüstü" width="100%">

#### Japonca ilan listesi

<img src="docs/screenshots/12-discover-ja-desktop.webp" alt="Japonca ilan başlıkları ve gecelik tutarlar — Japonca, masaüstü" width="100%">

#### Japonca konaklama detayı

<img src="docs/screenshots/13-kyoto-stay-ja-desktop.webp" alt="Japonca yerelleştirilmiş başlık ile fotoğraf düzeni — Japonca, masaüstü" width="100%">

</details>

<details>
<summary><strong>Kyoto rehberi ve haritalar</strong> · 10 görsel</summary>

#### Gezilecek yerler

<img src="docs/screenshots/14-kyoto-attractions-en-desktop.webp" alt="Turistik noktalar dizini ve yer araması — İngilizce, masaüstü" width="100%">

#### Kyoto rotaları

<img src="docs/screenshots/14-kyoto-content-en-desktop.webp" alt="Site içeriklerinden seçilebilen gezi rotaları — İngilizce, masaüstü" width="100%">

#### Bölge rehberi

<img src="docs/screenshots/14-kyoto-districts-en-desktop.webp" alt="Kyoto ilçeleri için arama ve listeleme ekranı — İngilizce, masaüstü" width="100%">

#### Sık sorulan sorular

<img src="docs/screenshots/14-kyoto-faq-en-desktop.webp" alt="Ziyaretçilerin inceleyebileceği soru ve yanıtlar — İngilizce, masaüstü" width="100%">

#### Seyahat yazıları

<img src="docs/screenshots/14-kyoto-guides-en-desktop.webp" alt="Kyoto seyahat rehberlerinin listesi — İngilizce, masaüstü" width="100%">

#### Turistik nokta detayı

<img src="docs/screenshots/16-attractions-article-en-desktop.webp" alt="Seçilen ziyaret noktasının tanıtım metni — İngilizce, masaüstü" width="100%">

#### Örnek rota detayı

<img src="docs/screenshots/16-content-article-en-desktop.webp" alt="Şehir içeriğinden açılan gezi önerisi — İngilizce, masaüstü" width="100%">

#### İlçe profili

<img src="docs/screenshots/16-districts-article-en-desktop.webp" alt="Kyoto’nun seçilen bölgesi hakkında bilgiler — İngilizce, masaüstü" width="100%">

#### Soru detay sayfası

<img src="docs/screenshots/16-faq-article-en-desktop.webp" alt="Tek bir soruya ait açıklamanın görünümü — İngilizce, masaüstü" width="100%">

#### Rehber okuma ekranı

<img src="docs/screenshots/16-guides-article-en-desktop.webp" alt="Seçilen seyahat yazısı ve Kyoto fotoğrafı — İngilizce, masaüstü" width="100%">

</details>

<details>
<summary><strong>İletişim, üyelik ve hesap erişimi</strong> · 7 görsel</summary>

#### KYO STAYS hakkında

<img src="docs/screenshots/17-about-en-desktop.webp" alt="Projenin kapsamını tanıtan bilgi sayfası — İngilizce, masaüstü" width="100%">

#### İletişim formu

<img src="docs/screenshots/17-contact-en-desktop.webp" alt="Ziyaretçinin konu ve mesaj girebildiği form — İngilizce, masaüstü" width="100%">

#### Üye girişi

<img src="docs/screenshots/17-login-en-desktop.webp" alt="E-posta ve parola alanlarıyla oturum açma — İngilizce, masaüstü" width="100%">

#### Bülten aboneliği

<img src="docs/screenshots/17-newsletter-en-desktop.webp" alt="Bültene katılmak için e-posta giriş alanı — İngilizce, masaüstü" width="100%">

#### Parola kurtarma

<img src="docs/screenshots/17-recovery-en-desktop.webp" alt="Parola sıfırlama bağlantısı talep formu — İngilizce, masaüstü" width="100%">

#### Yeni üyelik

<img src="docs/screenshots/17-register-en-desktop.webp" alt="Ad, soyad, e-posta ve parola alanlarıyla kayıt — İngilizce, masaüstü" width="100%">

#### E-posta doğrulama

<img src="docs/screenshots/17-verification-en-desktop.webp" alt="Doğrulama bağlantısını yeniden isteme ekranı — İngilizce, masaüstü" width="100%">

</details>

<details>
<summary><strong>Üye paneli ve kişisel listeler</strong> · 10 görsel</summary>

#### Hesabım

<img src="docs/screenshots/20-member-index-tr-desktop.webp" alt="Seyahat, favori ve okunmamış bildirim özeti — Türkçe, masaüstü" width="100%">

#### Profil yönetimi

<img src="docs/screenshots/20-member-profile-tr-desktop.webp" alt="Üyenin kişisel profilini düzenlediği form — Türkçe, masaüstü" width="100%">

#### Oturum güvenliği

<img src="docs/screenshots/20-member-security-tr-desktop.webp" alt="Parola değiştirme ve diğer oturumları sonlandırma seçenekleri — Türkçe, masaüstü" width="100%">

#### E-posta değişikliği

<img src="docs/screenshots/20-member-changeemail-tr-desktop.webp" alt="Yeni adres ve mevcut parola için doğrulama formu — Türkçe, masaüstü" width="100%">

#### Hesap tercihleri

<img src="docs/screenshots/20-member-preferences-tr-desktop.webp" alt="Dil, para birimi ve iletişim tercihleri — Türkçe, masaüstü" width="100%">

#### Bildirim merkezi

<img src="docs/screenshots/20-member-notifications-tr-desktop.webp" alt="Üyenin rezervasyon bildirimleri ve okundu işlemi — Türkçe, masaüstü" width="100%">

#### Favori konaklamalar

<img src="docs/screenshots/20-member-favorites-tr-desktop.webp" alt="Kaydedilen ilanlar ve karşılaştırmaya ekleme kontrolleri — Türkçe, masaüstü" width="100%">

#### Konaklama karşılaştırması

<img src="docs/screenshots/20-member-comparison-tr-desktop.webp" alt="Evlerin fotoğraf, kapasite, olanak ve fiyatlarını karşılaştıran tablo — Türkçe, masaüstü" width="100%">

#### Yorumlarım

<img src="docs/screenshots/20-member-reviews-tr-desktop.webp" alt="Üyenin puanları ve yorum yönetimi — Türkçe, masaüstü" width="100%">

#### Yorum düzenleme

<img src="docs/screenshots/22-review-editor-tr-desktop.webp" alt="Puan ve konaklama deneyimi metninin güncellenmesi — Türkçe, masaüstü" width="100%">

</details>

<details>
<summary><strong>Rezervasyon, seyahat ve iptal akışı</strong> · 9 görsel</summary>

#### Rezervasyon formu

<img src="docs/screenshots/23-booking-form-en-desktop.webp" alt="Seçilen giriş ve çıkış tarihleri ile misafir sayısı — İngilizce, masaüstü" width="100%">

#### Rezervasyon özeti

<img src="docs/screenshots/24-review-booking-en-desktop.webp" alt="Geçici tutma süresi, gece fiyatı ve toplam tutar — İngilizce, masaüstü" width="100%">

#### Rezervasyonun oluşturulması

<img src="docs/screenshots/25-booking-success-en-desktop.webp" alt="İşlem sonrası rezervasyon kodu ve başlangıç durumu — İngilizce, masaüstü" width="100%">

#### Seyahatlerim

<img src="docs/screenshots/20-member-trips-tr-desktop.webp" alt="Üyenin rezervasyon listesi ve durum filtreleri — Türkçe, masaüstü" width="100%">

#### Seyahat detayı

<img src="docs/screenshots/21-trip-tr-desktop.webp" alt="Rezervasyon geçmişi ve PDF indirme bağlantısı — Türkçe, masaüstü" width="100%">

#### Yaklaşan konaklamalar

<img src="docs/screenshots/26-upcoming-en-desktop.webp" alt="Gelecek tarihli rezervasyonların filtrelenmiş listesi — İngilizce, masaüstü" width="100%">

#### Geçmiş seyahatler

<img src="docs/screenshots/27-past-en-desktop.webp" alt="Önceki konaklamaların tarih ve tutarları — İngilizce, masaüstü" width="100%">

#### İptal talebi oluşturma

<img src="docs/screenshots/28-booking-cancellation-en-desktop.webp" alt="Rezervasyon detayında iptal gerekçesi alanı — İngilizce, masaüstü" width="100%">

#### İptal ve iade takibi

<img src="docs/screenshots/20-member-cancellations-tr-desktop.webp" alt="İptal kararları ve simüle iade durumları — Türkçe, masaüstü" width="100%">

</details>

<details>
<summary><strong>HANA AI ve seyahat planları (simülasyon)</strong> · 4 görsel</summary>

#### Üç günlük Kyoto planı

<img src="docs/screenshots/29-hana-simulated-plan-en-desktop.webp" alt="Higashiyama, Arashiyama ve Fushimi için simüle edilmiş günlük program — İngilizce, masaüstü" width="100%">

#### Sohbet ve kayıtlı planlar

<img src="docs/screenshots/30-hana-simulated-history-en-desktop.webp" alt="Örnek konuşmayı sürdürme, plan düzenleme ve PDF seçenekleri — İngilizce, masaüstü" width="100%">

#### Japonca sohbet paneli

<img src="docs/screenshots/32-hana-simulated-panel-ja-desktop.webp" alt="Ana sayfanın üzerinde açılan örnek Japonca HANA yanıtı — Japonca, masaüstü" width="100%">

#### Planın harita görünümü

<img src="docs/screenshots/33-hana-simulated-map-en-desktop.webp" alt="Simüle edilmiş plandaki bölgelerin harita üzerinde gösterimi — İngilizce, masaüstü" width="100%">

</details>

<details>
<summary><strong>Yönetim paneli, grafikler ve takvim</strong> · 6 görsel</summary>

#### Yönetim paneli

<img src="docs/screenshots/40-dashboard-tr-desktop.webp" alt="Tarih filtreleri, konaklama göstergeleri ve rezervasyon grafikleri — Türkçe, masaüstü" width="100%">

#### Büyütülmüş grafik

<img src="docs/screenshots/41-chart-tr-desktop.webp" alt="Ayrıntılı inceleme penceresinde aylık rezervasyon grafiği — Türkçe, masaüstü" width="100%">

#### Japonca yönetim paneli

<img src="docs/screenshots/53-dashboard-ja-desktop.webp" alt="Yönetim menüsü ve gösterge başlıklarının Japonca karşılıkları — Japonca, masaüstü" width="100%">

#### Doluluk takvimi

<img src="docs/screenshots/43-calendar-tr-desktop.webp" alt="Aylık görünümde günlere göre rezervasyon sayıları — Türkçe, masaüstü" width="100%">

#### Japonca doluluk takvimi

<img src="docs/screenshots/54-calendar-ja-desktop.webp" alt="Japonca ay ve gün gösterimiyle takvim — Japonca, masaüstü" width="100%">

#### Günlük doluluk detayı

<img src="docs/screenshots/58-occupancy-day-en-desktop.webp" alt="Seçilen günün konaklama ve rezervasyon durumları — İngilizce, masaüstü" width="100%">

</details>

<details>
<summary><strong>Yönetim panelinde konaklama ve üyeler</strong> · 16 görsel</summary>

#### Rezervasyon kayıtları

<img src="docs/screenshots/43-reservations-en-desktop.webp" alt="Liste, durum filtresi ve rapor indirme seçenekleri — İngilizce, masaüstü" width="100%">

#### Yönetici rezervasyon detayı

<img src="docs/screenshots/44-reservation-details-en-desktop.webp" alt="Seçilen kaydın misafir, tarih ve tutar bilgileri — İngilizce, masaüstü" width="100%">

#### Yönetici rezervasyon formu

<img src="docs/screenshots/48-new-booking-tr-desktop.webp" alt="Konaklama ve kullanıcı seçimiyle yeni rezervasyon — Türkçe, masaüstü" width="100%">

#### İptal kararları

<img src="docs/screenshots/43-cancellation-tr-desktop.webp" alt="İptal taleplerinin gerekçeleri ve karar alanı — Türkçe, masaüstü" width="100%">

#### İade işlemleri

<img src="docs/screenshots/55-refunds-en-desktop.webp" alt="Simülasyon kapsamındaki tutar ve iade durumları — İngilizce, masaüstü" width="100%">

#### İlan yönetimi

<img src="docs/screenshots/43-houses-tr-desktop.webp" alt="Konaklama envanteri ve kayıt işlemleri — Türkçe, masaüstü" width="100%">

#### İlan düzenleme

<img src="docs/screenshots/45-house-edit-tr-desktop.webp" alt="Seçili evin açıklama ve özelliklerinin güncellenmesi — Türkçe, masaüstü" width="100%">

#### Yeni konaklama

<img src="docs/screenshots/48-new-house-tr-desktop.webp" alt="Yayınlanacak bir ilan için veri giriş formu — Türkçe, masaüstü" width="100%">

#### Kategori yönetimi

<img src="docs/screenshots/43-categories-tr-desktop.webp" alt="Konaklama kategorileri ve düzenleme bağlantıları — Türkçe, masaüstü" width="100%">

#### Kategori düzenleme

<img src="docs/screenshots/46-category-edit-tr-desktop.webp" alt="Mevcut kategori bilgilerinin düzenlendiği form — Türkçe, masaüstü" width="100%">

#### Kategori oluşturma

<img src="docs/screenshots/48-new-category-tr-desktop.webp" alt="Yeni konaklama kategorisi tanımlama alanları — Türkçe, masaüstü" width="100%">

#### Yorum moderasyonu

<img src="docs/screenshots/43-reviews-tr-desktop.webp" alt="Puan, durum ve yorum inceleme seçenekleri — Türkçe, masaüstü" width="100%">

#### Yönetici yorum formu

<img src="docs/screenshots/48-new-review-tr-desktop.webp" alt="Bir rezervasyonla ilişkilendirilen yeni değerlendirme — Türkçe, masaüstü" width="100%">

#### Üye yönetimi

<img src="docs/screenshots/43-users-tr-desktop.webp" alt="Hesaplar, roller ve aktiflik bilgileri — Türkçe, masaüstü" width="100%">

#### Üye detay sayfası

<img src="docs/screenshots/47-user-details-tr-desktop.webp" alt="Yönetici görünümünde seçilen demo hesabın bilgileri — Türkçe, masaüstü" width="100%">

#### Kullanıcı oluşturma

<img src="docs/screenshots/48-new-user-tr-desktop.webp" alt="Hesap bilgileri ve rol seçimi formu — Türkçe, masaüstü" width="100%">

</details>

<details>
<summary><strong>Katalog, iletişim ve sistem yönetimi</strong> · 18 görsel</summary>

#### Olanak kataloğu

<img src="docs/screenshots/49-catalog-amenities-en-desktop.webp" alt="Konaklama olanaklarının yönetim listesi — İngilizce, masaüstü" width="100%">

#### Turistik nokta yönetimi

<img src="docs/screenshots/49-catalog-attractions-en-desktop.webp" alt="Kaydedilen gezi noktaları ve düzenleme işlemleri — İngilizce, masaüstü" width="100%">

#### İçerik yönetimi

<img src="docs/screenshots/49-catalog-content-en-desktop.webp" alt="Site içeriği ve örnek rotaların yönetim görünümü — İngilizce, masaüstü" width="100%">

#### Bölge yönetimi

<img src="docs/screenshots/49-catalog-districts-en-desktop.webp" alt="Kyoto ilçe kayıtlarının yönetim tablosu — İngilizce, masaüstü" width="100%">

#### SSS yönetimi

<img src="docs/screenshots/49-catalog-faq-en-desktop.webp" alt="Soru ve yanıt kayıtlarının listesi — İngilizce, masaüstü" width="100%">

#### Rehber yönetimi

<img src="docs/screenshots/49-catalog-guides-en-desktop.webp" alt="Seyahat yazılarının yönetim ekranı — İngilizce, masaüstü" width="100%">

#### Site ayarları

<img src="docs/screenshots/49-catalog-settings-en-desktop.webp" alt="Site adı ile giriş ve çıkış saatleri gibi ayarlar — İngilizce, masaüstü" width="100%">

#### Turistik nokta düzenleme

<img src="docs/screenshots/50-edit-attractions-en-desktop.webp" alt="Seçili turistik noktaya ait içerik alanları — İngilizce, masaüstü" width="100%">

#### Bölge düzenleme

<img src="docs/screenshots/50-edit-districts-en-desktop.webp" alt="İlçe başlıkları ve açıklamaları için düzenleme formu — İngilizce, masaüstü" width="100%">

#### Rehber düzenleme

<img src="docs/screenshots/50-edit-guides-en-desktop.webp" alt="Seyahat yazısı için çok dilli içerik alanları — İngilizce, masaüstü" width="100%">

#### İçerik çevirileri

<img src="docs/screenshots/56-admin-translations-en-desktop.webp" alt="Site metninin farklı dillerde düzenlenmesi — İngilizce, masaüstü" width="100%">

#### Sistem hareketleri

<img src="docs/screenshots/51-engagement-activity-en-desktop.webp" alt="Örnek kullanıcı işlemleri ve kayıt zamanları — İngilizce, masaüstü" width="100%">

#### İletişim mesajları

<img src="docs/screenshots/51-engagement-contact-en-desktop.webp" alt="Ziyaretçiden gelen mesaj ve yanıt formu — İngilizce, masaüstü" width="100%">

#### Abonelik yönetimi

<img src="docs/screenshots/51-engagement-newsletter-en-desktop.webp" alt="Örnek bülten aboneleri ve abonelik durumları — İngilizce, masaüstü" width="100%">

#### Bildirim oluşturma

<img src="docs/screenshots/51-engagement-notifications-en-desktop.webp" alt="Alıcı ve farklı dillerde bildirim metni seçimi — İngilizce, masaüstü" width="100%">

#### Bildirim geçmişi

<img src="docs/screenshots/57-notification-feed-en-desktop.webp" alt="Üyelere ait uygulama içi bildirimlerin listesi — İngilizce, masaüstü" width="100%">

#### E-posta kuyruğu

<img src="docs/screenshots/51-engagement-outbox-en-desktop.webp" alt="İleti amacı, taşıma durumu ve oluşturulma tarihi — İngilizce, masaüstü" width="100%">

#### HANA yapılandırma görünümü

<img src="docs/screenshots/52-hana-configuration-en-desktop.webp" alt="Test ortamında model bilgisi ve istek sınırları — İngilizce, masaüstü" width="100%">

</details>

<details>
<summary><strong>Mobil ekranlar</strong> · 17 görsel</summary>

#### Ana sayfa · Mobil

<img src="docs/screenshots/60-home-tr-mobile.webp" alt="Küçük ekranlarda ana görsel ve hızlı arama — Türkçe, mobil" width="320">

#### Mobil navigasyon · Mobil

<img src="docs/screenshots/61-menu-tr-mobile.webp" alt="Açılmış menü ve Kyoto rehberi bağlantıları — Türkçe, mobil" width="320">

#### İlan koleksiyonu · Mobil

<img src="docs/screenshots/62-collection-tr-mobile.webp" alt="Ekran genişliğine uyarlanan konaklama kartları — Türkçe, mobil" width="320">

#### Mobil arama paneli · Mobil

<img src="docs/screenshots/63-filters-tr-mobile.webp" alt="Açılır filtrelerde fiyat, tarih ve misafir seçimi — Türkçe, mobil" width="320">

#### Konaklama sayfası · Mobil

<img src="docs/screenshots/64-stay-en-mobile.webp" alt="Konaklama başlığı ve uyarlanabilir galeri — İngilizce, mobil" width="320">

#### Takvimden gün seçimi · Mobil

<img src="docs/screenshots/65-dates-en-mobile.webp" alt="Tarih seçimi ve rezervasyon alanı — İngilizce, mobil" width="320">

#### Japonca rehber · Mobil

<img src="docs/screenshots/66-guide-ja-mobile.webp" alt="Kyoto yazıları ve Japonca arama alanı — Japonca, mobil" width="320">

#### Japonca oturum açma · Mobil

<img src="docs/screenshots/67-signin-ja-mobile.webp" alt="Japonca hesap giriş formu — Japonca, mobil" width="320">

#### HANA sohbeti (simülasyon) · Mobil

<img src="docs/screenshots/68-hana-simulated-en-mobile.webp" alt="Simüle edilmiş konaklama önerisi ve ilan kartları — İngilizce, mobil" width="320">

#### Fotoğraf inceleme · Mobil

<img src="docs/screenshots/69-lightbox-en-mobile.webp" alt="Mobil tam ekran galeri ve geçiş düğmeleri — İngilizce, mobil" width="320">

#### Yönetim özeti · Mobil

<img src="docs/screenshots/70-analytics-en-mobile.webp" alt="Dar ekran düzeninde yönetim göstergeleri — İngilizce, mobil" width="320">

#### Koyu tema · Mobil

<img src="docs/screenshots/71-dark-analytics-en-mobile.webp" alt="Koyu temadaki yönetim göstergeleri ve grafikler — İngilizce, mobil" width="320">

#### Yönetim menüsü · Mobil

<img src="docs/screenshots/72-admin-navigation-en-mobile.webp" alt="Modül bağlantıları ve daraltılabilir yan menü — İngilizce, mobil" width="320">

#### Mobil favoriler · Mobil

<img src="docs/screenshots/73-member-favorites-tr-mobile.webp" alt="Kaydedilen konaklamaların tek sütunlu görünümü — Türkçe, mobil" width="320">

#### Mobil üye paneli · Mobil

<img src="docs/screenshots/74-member-dashboard-tr-mobile.webp" alt="Kişisel hesap özeti ve modül bağlantıları — Türkçe, mobil" width="320">

#### Mobil seyahatler · Mobil

<img src="docs/screenshots/75-member-trips-tr-mobile.webp" alt="Rezervasyonların küçük ekrandaki liste görünümü — Türkçe, mobil" width="320">

#### Mobil bölge haritası · Mobil

<img src="docs/screenshots/76-ward-atlas-ja-mobile.webp" alt="Japonca Kyoto ilçeleri ve seçim haritası — Japonca, mobil" width="320">

</details>

<details>
<summary><strong>Tablet ekranları</strong> · 10 görsel</summary>

#### Ana sayfa · Tablet

<img src="docs/screenshots/60-home-tr-tablet.webp" alt="Küçük ekranlarda ana görsel ve hızlı arama — Türkçe, tablet" width="540">

#### İlan koleksiyonu · Tablet

<img src="docs/screenshots/62-collection-tr-tablet.webp" alt="Ekran genişliğine uyarlanan konaklama kartları — Türkçe, tablet" width="540">

#### Konaklama sayfası · Tablet

<img src="docs/screenshots/64-stay-en-tablet.webp" alt="Konaklama başlığı ve uyarlanabilir galeri — İngilizce, tablet" width="540">

#### Takvimden gün seçimi · Tablet

<img src="docs/screenshots/65-dates-en-tablet.webp" alt="Tarih seçimi ve rezervasyon alanı — İngilizce, tablet" width="540">

#### Japonca rehber · Tablet

<img src="docs/screenshots/66-guide-ja-tablet.webp" alt="Kyoto yazıları ve Japonca arama alanı — Japonca, tablet" width="540">

#### Japonca oturum açma · Tablet

<img src="docs/screenshots/67-signin-ja-tablet.webp" alt="Japonca hesap giriş formu — Japonca, tablet" width="540">

#### HANA sohbeti (simülasyon) · Tablet

<img src="docs/screenshots/68-hana-simulated-en-tablet.webp" alt="Simüle edilmiş konaklama önerisi ve ilan kartları — İngilizce, tablet" width="540">

#### Yönetim özeti · Tablet

<img src="docs/screenshots/70-analytics-en-tablet.webp" alt="Dar ekran düzeninde yönetim göstergeleri — İngilizce, tablet" width="540">

#### Koyu tema · Tablet

<img src="docs/screenshots/71-dark-analytics-en-tablet.webp" alt="Koyu temadaki yönetim göstergeleri ve grafikler — İngilizce, tablet" width="540">

#### Yönetim menüsü · Tablet

<img src="docs/screenshots/72-admin-navigation-en-tablet.webp" alt="Modül bağlantıları ve daraltılabilir yan menü — İngilizce, tablet" width="540">

</details>

## Kurulum

Aşağıdaki adımlar Windows ve PowerShell için hazırlanmıştır. Komutları `Stayholm.sln` dosyasının bulunduğu proje kökünde çalıştırın.

### 1. Gereksinimleri hazırlayın

- [.NET SDK](https://dotnet.microsoft.com/download/dotnet/9.0) ile `net9.0` hedefini derleyebilen bir SDK ve ASP.NET Core 9 çalışma zamanı
- [MongoDB Community Server](https://www.mongodb.com/try/download/community) ve çalışan bir yerel MongoDB sunucusu. MongoDB Compass isteğe bağlı bir yönetim aracıdır.
- PDF oluşturma ve ilgili otomatik test için Windows üzerinde `Program Files\Google\Chrome\Application\chrome.exe` yolunda Google Chrome
- Paketleri ilk kez geri yüklemek için NuGet erişimi. Harita, hava durumu, döviz kurları ve Gemini için internet bağlantısı gerekir.

```powershell
dotnet --list-sdks
dotnet --list-runtimes
Test-NetConnection localhost -Port 27017
```

Çalışma zamanı listesinde `Microsoft.AspNetCore.App 9.x` ve `Microsoft.NETCore.App 9.x` satırlarını kontrol edin. Varsayılan MongoDB bağlantısında port testi başarılı olmalıdır. Yerel sunucunun hizmet adı, kurulum yönteminize göre değişebilir.

### 2. Yerel ayarları oluşturun ve derleyin

Önerilen yol, [yerel kurulum betiğini](tools/Initialize-Local.ps1) çalıştırmaktır.

```powershell
./tools/Initialize-Local.ps1
```

Betik, `Stayholm/appsettings.json` yoksa bu dosyayı [örnek ayarlardan](Stayholm/appsettings.Example.json) oluşturur. Var olan ayarların üzerine yazmaz. NuGet paketlerini geri yükleyip çözümü derler. MongoDB’ye kayıt eklemez.

Aynı adımları elle uygulamak isterseniz betik yerine aşağıdaki komutları kullanın.

```powershell
if (-not (Test-Path -LiteralPath ./Stayholm/appsettings.json)) {
    Copy-Item ./Stayholm/appsettings.Example.json ./Stayholm/appsettings.json
}
dotnet restore Stayholm.sln --configfile tools/NuGet.Config -p:NuGetAuditMode=all
dotnet build Stayholm.sln --no-restore
```

| Ayar | Varsayılan | İşlev |
|---|---|---|
| `DatabaseSettingsKey:ConnectionString` | `mongodb://localhost:27017` | Yerel MongoDB bağlantısı |
| `DatabaseSettingsKey:DatabaseName` | `AirbnbDb` | Uygulama ve Kyoto demo verileri |
| `Reservation:HoldMinutes` | `15` | Geçici tutma süresi, dakika |
| `Reservation:CalendarCollectionName` | `BookingCalendars` | Konaklama takvimlerinin koleksiyonu |
| `PhaseTwo:PublicBaseUrl` | `http://localhost:5058` | E-posta bağlantılarının temel adresi |
| `PhaseTwo:VerificationMinutes` / `ResetMinutes` | `1440` / `30` | Doğrulama ve parola sıfırlama bağlantılarının ömrü |

Özel bağlantı kullanıyorsanız web uygulaması ve yönetici aracının aynı veritabanına erişmesi için aynı PowerShell oturumunda `DatabaseSettingsKey__ConnectionString` ve `DatabaseSettingsKey__DatabaseName` ortam değişkenlerini kullanabilirsiniz. Koleksiyon adları için örnek dosyadaki varsayılanları koruyun.

### 3. Kyoto demo verilerini yükleyin

Bu adım isteğe bağlıdır ve yerel veritabanına yazar. İlk kurulumda boş bir yerel `AirbnbDb` kullanın. Bu adla mevcut bir veritabanınız varsa komutu çalıştırmadan önce doğru sunucuyu hedeflediğinizi kontrol edin ve yedek alın.

```powershell
dotnet run --project Stayholm --launch-profile http --no-build -- --seed-kyoto
```

Komut, [galeri listesini](Stayholm/kyoto-gallery.txt) kontrol eder, veriyi yükler ve kapanır. `KyotoDemo-v1` işareti ve sabit kayıt kimlikleri sayesinde tamamlanan yükleme tekrar çalıştırıldığında aynı demo kümesi çoğaltılmaz. Yükleyici yalnızca `AirbnbDb` ve testler için ayrılan `StayholmTestDb` adlarını kabul eder.

| Demo verisi | Adet |
|---|---:|
| Kategori / bölge / olanak | 8 / 10 / 30 |
| Konaklama / galeri fotoğrafı | 40 / 200 |
| Turistik nokta / kısa rehber | 30 / 20 |
| Sık sorulan soru / örnek rota | 20 / 10 |
| Pasif kullanıcı / yorum | 50 / 150 |
| Rezervasyon / iptal / simüle iade | 180 / 15 / 15 |

Bu sayılar [demo kümesine](docs/PHASE3_REPORT.md) aittir. Mevcut kayıtlar ve sonradan eklediğiniz veriler paneldeki toplamları değiştirebilir. Demo kullanıcıları pasiftir ve ortak giriş parolaları yoktur.

### 4. İlk yönetici hesabını oluşturun

```powershell
./tools/Bootstrap-Admin.ps1
```

Betik e-posta adresini ve en az 12 karakterlik parolayı etkileşimli olarak ister. Parola ekranda gösterilmez. Araç, veritabanında zaten bir yönetici varsa ikinci bir başlangıç yöneticisi oluşturmaz. Web uygulamasının User Secrets ayarlarını doğrudan okumadığı için özel MongoDB bağlantısında ikinci adımdaki ortam değişkenlerini kullanın.

### 5. Uygulamayı başlatın

```powershell
dotnet run --project Stayholm --launch-profile http --no-build
```

- [Ana sayfa](http://localhost:5058/) · [Konaklama keşfi](http://localhost:5058/Explore) · [HANA](http://localhost:5058/Hana)
- [Giriş](http://localhost:5058/Account/Login) · [Kayıt](http://localhost:5058/Account/Register) · [Üye paneli](http://localhost:5058/Member)
- [Yönetim paneli](http://localhost:5058/Dashboard) — yönetici rolü gerekir.

HTTPS profili için güvenilir bir yerel geliştirme sertifikasıyla `dotnet run --project Stayholm --launch-profile https --no-build` komutunu kullanın. Bu profilde uygulamanın HTTPS adresi `https://localhost:7003` olur. E-posta bağlantılarını da bu adresle kullanacaksanız `PhaseTwo:PublicBaseUrl` değerini güncelleyin.

### 6. HANA için Gemini erişimini ayarlayın (isteğe bağlı)

Uygulama Gemini anahtarı olmadan da başlatılabilir. Canlı öneriler için [Google AI Studio](https://aistudio.google.com/) üzerinden kendi projenize ait bir anahtar oluşturun. Seçilen modelin hesabınızda kullanılabilir olduğunu ve ücretsiz kota koşullarını kontrol edin. `Hana:FreeProjectConfirmed` uygulamanın yerel onay ayarıdır. Google hesabının faturalandırma durumunu değiştirmez.

Visual Studio’da **Stayholm → Kullanıcı Gizli Bilgilerini Yönet** menüsünden aşağıdaki alanları mevcut User Secrets dosyanıza ekleyin. Yer tutucuyu yalnızca kendi bilgisayarınızda değiştirin. Ücretsiz proje koşullarını doğruladıktan sonra `Hana:FreeProjectConfirmed` değerini `true` yapın.

```json
{
  "Hana:ApiKey": "<YEREL_GEMINI_ANAHTARI>",
  "Hana:Model": "gemini-3.5-flash-lite",
  "Hana:FreeProjectConfirmed": false
}
```

Projenin `UserSecretsId` değeri tanımlıdır. Komut satırında anahtarı geçmişe yazmadan girmek için aşağıdaki PowerShell seçeneğini kullanabilirsiniz.

```powershell
$secret = Read-Host 'Gemini API anahtarı' -AsSecureString
try {
    @{ 'Hana:ApiKey' = [System.Net.NetworkCredential]::new('', $secret).Password } |
        ConvertTo-Json -Compress | dotnet user-secrets set --project Stayholm
} finally {
    $secret.Dispose()
}
# Ücretsiz proje koşullarını doğruladıktan sonra
dotnet user-secrets set "Hana:FreeProjectConfirmed" "true" --project Stayholm
```

Uygulamayı Development profiliyle yeniden başlatın. Model adı ve sağlanan kota zamanla değişebilir. Sohbete kişisel bilgi veya gizli değer girmeyin.

### 7. SMTP ve e-posta kuyruğu (isteğe bağlı)

Varsayılan olarak SMTP kapalıdır. Yeni üyelerin doğrulama bağlantıları ve parola sıfırlama iletileri korumalı e-posta kuyruğuna alınır. SMTP olmadan kullanıcıya doğrulama e-postası ulaşmaz. Bu nedenle kendi kendine kayıt akışını tamamlamak için erişebildiğiniz bir test posta kutusu ve SMTP taşıyıcısı gerekir.

SMTP kullanacaksanız aşağıdaki alanları **aynı User Secrets nesnesine** ekleyin. Yer tutucuları sağlayıcınızın değerleriyle değiştirin.

```json
{
  "Smtp:Enabled": false,
  "Smtp:Host": "<SMTP_SUNUCUSU>",
  "Smtp:Port": 587,
  "Smtp:User": "<SMTP_KULLANICISI>",
  "Smtp:Password": "<SMTP_UYGULAMA_PAROLASI>",
  "Smtp:From": "<YETKILI_GONDEREN_ADRESI>",
  "PhaseTwo:PublicBaseUrl": "http://localhost:5058"
}
```

MailKit, 465 numaralı portta bağlantı başlangıcından itibaren TLS, diğer portlarda STARTTLS kullanır. Gönderen adresini ve bekleyen iletileri kontrol edin. Yalnızca gönderim yapmak istiyorsanız `Smtp:Enabled` değerini `true` yapıp uygulamayı yeniden başlatın. Arka plan görevi bekleyen iletileri işleyebilir. SMTP sunucusunun kabulü, iletinin alıcının gelen kutusuna ulaştığını garanti etmez.

## Yerel Ayarlar ve Gizlilik

- [Örnek yapılandırma](Stayholm/appsettings.Example.json) paylaşılabilir varsayılanları içerir. Yerel `appsettings.json` ve ortama özgü ayar dosyaları [Git dışında tutulur](.gitignore).
- Gemini ve SMTP bilgilerini Development ortamında User Secrets ile veya `Hana__ApiKey` ve `Smtp__Password` gibi ortam değişkenleriyle yönetin. User Secrets verileri proje klasörünün dışında tutar, şifreli bir kasa sağlamaz.
- Development ortamında Data Protection anahtarları `Stayholm/.data/keys` altında saklanır. Windows’ta DPAPI koruması kullanılır. Bu anahtarlar silinirse mevcut korumalı kuyruk verileri okunamayabilir.
- `.vs/`, `bin/`, `obj/`, `artifacts/`, test çıktıları, günlükler, veritabanı yedekleri, sertifikalar ve yerel hesap dosyaları paylaşım kapsamı dışındadır. Gerçek hesap bilgilerini ve doğrulama bağlantılarını ekran görüntülerine eklemeyin.

> **Üretim öncesi not:** Bu sürüm eğitim ve yerel portföy kullanımı içindir. Üretimden önce desteklenen bir .NET sürümüne geçilmeli, bağımlılıklar güncellenmeli ve güvenlik yapılandırması yeniden değerlendirilmelidir. [Teknik denetim](docs/PHASE7_REPORT.md) ve [güvenlik notları](docs/SECURITY.md) ayrı tutulmuştur.

## Doğrulama

Yerel MongoDB çalışırken proje kökünden aşağıdaki komutu çalıştırabilirsiniz. Kaynakları değiştirdiyseniz önce çözümü yeniden derleyin.

```powershell
dotnet test Stayholm.Tests --no-build --no-restore
```

**Paylaşım için hazırlanan temiz kopyadaki son tam koşu:** 111 test geçti, 0 başarısız, 0 atlandı. Derleme hatasız tamamlandı. MongoDB entegrasyon testleri `StayholmTestDb` içinde benzersiz koleksiyon ön ekleri kullanır. Bu veritabanını yalnızca testler için ayırın.

| Alan | Doğrulanan senaryo |
|---|---|
| Rezervasyon | Çakışan 20 eşzamanlı tutma isteğinde tek başarı, aynı gün çıkış ve giriş, sunucuda fiyat hesaplama ve takvim onarımı |
| Üyelik | Tek kullanımlık kodlar, süre aşımı, rol veya hesap değişiminden sonra oturum iptali ve kayıt sahipliği |
| MVC ve HTTP | Giriş, yetki denetimleri, anti-forgery, yönetim işlemleri ve üç dilde kaynak anahtarları |
| Üye işlemleri | Favoriler, karşılaştırma, yorum sahipliği, yeniden moderasyon ve iptal/iade simülasyonu |
| HANA | Kontrollü HTTP yanıtlarıyla model hataları, kota, zaman aşımı, üç dil, test veritabanındaki fiyat ve müsaitlik eşleşmeleri |
| Belgeler ve e-posta | Chrome ile çok dilli PDF üretimi, ClosedXML ile hücre ve formül kontrolü, taklit e-posta taşıyıcısıyla kuyruk durumları |

[Canlı Gemini kontrolünde](docs/HANA_LIVE_CHECK_TR.md) Türkçe ve İngilizce konaklama önerileri ile Japonca üç günlük seyahat planı ayrıca sınandı. Bu sonuçlar önceki canlı kontrolü belgelemektedir. Otomatik testler canlı API erişimi gerektirmez.

Chrome üzerinde farklı ekran ölçüleri, temalar ve kullanıcı akışları incelendi. Gerçek SMTP teslimatı, tüm fiziksel cihazlar ve bütün tarayıcılar için doğrulama yapılmadı. Ekran görüntüleri bir yük testi veya kapsamlı güvenlik testi sonucu değildir.

## Proje Yapısı

```text
Stayholm/
├── Stayholm.sln                    Çözüm dosyası
├── Stayholm/                       ASP.NET Core MVC uygulaması
│   ├── Controllers/                HTTP istekleri ve eylemler
│   ├── Dtos/                       İşleme özel veri aktarım modelleri
│   ├── Entities/                   MongoDB belge modelleri
│   ├── Infrastructure/             MongoDB bağlamı, kurallar ve demo yükleyicisi
│   ├── Mapping/                    AutoMapper profilleri
│   ├── Models/                     Formlar ve ekran modelleri
│   ├── Properties/                 Yerel başlatma profilleri
│   ├── Resources/                  Türkçe, İngilizce ve Japonca kaynaklar
│   ├── Services/
│   │   ├── Abstract/               Servis sözleşmeleri
│   │   ├── Concrete/               İş kuralları ve veri işlemleri
│   │   └── Integrations/           Gemini, seyahat verileri, posta ve belgeler
│   ├── Settings/                   Yapılandırma sınıfları
│   ├── ViewComponents/             Yeniden kullanılan MVC bileşenleri
│   ├── Views/                      Razor sayfaları, düzenler ve parçalar
│   ├── wwwroot/                    CSS, JavaScript, görseller, fontlar ve harita
│   ├── appsettings.Example.json    Paylaşılabilir örnek ayarlar
│   ├── kyoto-gallery.txt           Demo ilanlarının fotoğraf sıralaması
│   ├── Program.cs                  Servis kaydı ve HTTP işlem hattı
│   └── Stayholm.csproj             Hedef framework ve NuGet bağımlılıkları
├── Stayholm.Tests/                 xUnit ve entegrasyon testleri
├── tools/
│   ├── Stayholm.Diagnostics/       Tanılama ve ilk yönetici aracı
│   ├── Initialize-Local.ps1        Yerel ayarlar, paket yükleme ve derleme
│   ├── Bootstrap-Admin.ps1         Etkileşimli yönetici oluşturma
│   └── NuGet.Config                Paket kaynağı
├── docs/
│   ├── screenshots/                Uygulamadan alınan WebP görüntüleri
│   └── …                           Teknik notlar, öğrenme rehberi ve denetimler
├── THIRD_PARTY_NOTICES.md          Üçüncü taraf kaynak ve lisans bilgileri
└── README.md                       Proje tanıtımı ve kurulum
```

## Kaynaklar ve Teşekkür

- **Fotoğraflar** — [Unsplash](https://unsplash.com/license), [galeri kaynakları](docs/PHASE3_PHOTOS.md) ve [marka görsellerinin kaynak listesi](THIRD_PARTY_NOTICES.md).
- **Yazı tipleri** — [Cormorant Garamond](Stayholm/wwwroot/brand/cormorant-garamond-LICENSE.txt) ve [Manrope](Stayholm/wwwroot/brand/manrope-LICENSE.txt), SIL Open Font License 1.1.
- **Harita ve coğrafi veriler** — [Leaflet](https://leafletjs.com/), [OpenStreetMap katkıcıları](https://www.openstreetmap.org/copyright) ve [Geoshape CODH/NII](https://geoshape.ex.nii.ac.jp/city/). Kyoto sınırları [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) kapsamında sadeleştirildi.
- **Servisler** — [Gemini API](https://ai.google.dev/gemini-api/docs), [Open-Meteo](https://open-meteo.com/) ve [Frankfurter](https://frankfurter.dev/).
- **Geliştirme araçları ve kütüphaneler** — [ASP.NET Core](https://learn.microsoft.com/aspnet/core/), [MongoDB C# Driver](https://www.mongodb.com/docs/drivers/csharp/current/), [Chart.js](https://www.chartjs.org/), [xUnit](https://xunit.net/), [Playwright](https://playwright.dev/) ve [diğer kütüphanelerin lisansları](THIRD_PARTY_NOTICES.md).

**M&Y Yazılım Eğitim Akademi**’ye ve eğitim boyunca rehberliği için **Murat Yücedağ**’a teşekkür ederim. Projenin akademik temelini 12. Dönem Akşam Grubu’nun **Proje 03 — Stayholm / MongoDB Konaklama ve Rezervasyon Yönetim Sistemi** çalışması oluşturuyor.
