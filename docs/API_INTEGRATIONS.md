# Harici servisler
Faz 1 harici ücretli hizmet kullanmaz. MongoDB mevcut yerel sunucudur.
Gemini, SMTP, hava durumu, döviz kuru, OSM/Leaflet ve PDF/XLSX dışa aktarma Faz 5'te ele alınacaktır. Henüz API anahtarı veya gerçek e-posta gönderimi yoktur.

Her servis için timeout, hata/fallback, kota, lisans/kullanım şartı ve veri minimizasyonu uygulanmalı. OSM attribution ve tile politikası ayrıca doğrulanmalı. JPY temel rezervasyon para birimi olarak kalmalı.


## Faz 2 e-posta altyapısı
IEmailService.QueueAsync artık şifreli MongoDB EmailOutbox kaydı oluşturur. SMTP taşıyıcı veya harici ağ gönderimi yoktur. Altyapı ve hata/yeniden deneme davranışı test edilir; teslimat test edilmiş gibi sunulmaz. Faz 5 bu kuyruktan ayrı transport worker'ı eklemelidir. PublicBaseUrl güvenli konfigürasyondur; Host header'dan bağlantı üretilmez.

 
## Faz 5 · HANA ve servisler

Visual Studio’da Stayholm projesinin Kullanıcı Gizli Dizilerini Yönet ekranını açın. Ortam değişkeninde iki nokta yerine çift alt çizgi kullanılır. Gerçek değerleri depoya veya sohbete yazmayın.

| Ayar | İşlev |
|---|---|
| Hana:ApiKey | Google AI Studio anahtarı |
| Hana:FreeProjectConfirmed | Yalnızca faturalandırması kapalı projeyi kontrol edince true yapın. Uygulama ödeme durumunu Google’dan doğrulayamaz. |
| Hana:Model | Varsayılan gemini-3.5-flash-lite, diğer izinli seçenek gemini-3.1-flash-lite |
| Smtp:Host, Smtp:Port, Smtp:User, Smtp:Password, Smtp:From | SMTP sunucusu ve kimlik bilgileri. Varsayılan 587 STARTTLS, 465 doğrudan TLS. |
| Smtp:Enabled | Varsayılan false. True olunca süresi geçmemiş eski kuyruk dahil gerçek teslimat başlar. Önce alıcıları ve test hesabını kontrol edin. StayholmTestDb otomatik gönderime kapalıdır. |
| PhaseTwo:PublicBaseUrl | Bağlantılarda kullanılan güvenilir adres. Yerel dışı kullanımda erişilebilir HTTPS adresi gerekir. |

[Model](https://ai.google.dev/gemini-api/docs/models/gemini-3.5-flash-lite) ve [standart fiyat tablosu](https://ai.google.dev/gemini-api/docs/pricing) ücretsiz katmanda metin giriş ve çıkışını kapsıyor. [Proje kotası](https://ai.google.dev/gemini-api/docs/rate-limits) AI Studio’da görülür. Ücretsiz katmanda girdiler ürün geliştirme amacıyla kullanılabilir. store=false etkileşimin sonraki çağrılar için saklanmasını kapatır. Sağlayıcının tüm veri kullanımını kapatmaz. HANA son filtreleri, herkese açık seçenek adlarını ve mevcut mesajı gönderir. Kişisel bilgi filtresi her olası kişisel veriyi yakalayamaz.

[Interactions REST](https://ai.google.dev/api/interactions) v1beta, Api-Revision 2026-05-20 ve [yapılandırılmış çıktı](https://ai.google.dev/gemini-api/docs/structured-output) kullanılır. 22 saniye, 1024 çıktı tokenı, 650 karakter giriş, hesap veya IP başına dakikada 10 HANA isteği. Günlüklerde model, durum ve bildirilen token sayısı var. Yönetici yapılandırma durumu /Hana/Settings üzerinden okunur.

[Open-Meteo](https://open-meteo.com/en/docs) ücretsiz katmanı ticari olmayan demo içindir. [Frankfurter](https://frankfurter.dev/) referans kurları işlem fiyatı değildir. Hava 20 dakika, kur 120 dakika, hata 45 saniye önbellekte tutulur. [Leaflet](https://leafletjs.com/download.html) yereldir. [OSM](https://operations.osmfoundation.org/policies/tiles/) karoları yalnız harita açılınca yüklenir. Üretim trafiği için koşulları yeniden inceleyin.
