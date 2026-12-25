# Standalone rezervasyon algoritması
## Karar
Kullanıcının son kararı: mevcut MongoDB Standalone, localhost:27017 ve AirbnbDb korunacak. Replica set dönüşümü yapılmadı; servis/konfigürasyon/port değiştirilmedi. Replica set komutu uygulama kodunda yoktur.

## İki farklı kavram
- Hold: süreli, varsayılan 15 dakika. ReservationOptions.HoldMinutes ile 1–60 dakika arasında ayarlanır.
- Pending: kalıcı rezervasyon; yönetici onayı bekler. Hold süresi dolduğu için otomatik silinmez/iptal olmaz.
Yalnız rezervasyon durumları Pending, Confirmed, Completed, Cancelled'dır. Hold bu enum'a beşinci durum eklemez.

## Tek belge atomikliği
Her konaklama için BookingCalendars içinde _id=HouseId olan bir belge vardır. Version ve Entries birlikte saklanır. İstek belgeyi okur, geçerli hold/rezervasyonlarla çakışmayı kontrol eder, yeni kaydı ekler ve yalnız okuduğu Version hâlâ aynıysa ReplaceOne yapar. Başarılı yazma Version'ı artırır. Diğer istek eski sürümü yazamaz; yeniden okuyup kontrol eder.

İlk belge yaratılırken _id benzersizliği yarışan insert'leri engeller. Yazma W1+journal ile kalıcı günlük onayı ister. Process-local lock kullanılmaz; farklı uygulama instance'ları aynı atomik belgeyi paylaşır. En fazla 40 denemeden sonra kontrollü yoğunluk hatası verilir.

Çakışma: newCheckIn < existingCheckOut && newCheckOut > existingCheckIn. Giriş dahil, çıkış hariçtir. Aynı gün çıkış/giriş çakışmaz. Cancelled engellemez. Süresi dolan, henüz commit edilmemiş hold'lar engellemez ve sonraki yazmada temizlenir; TTL zamanlamasına güvenilmez.

## Fiyat ve commit
Kapasite, aktif kullanıcı/konaklama ve 1–90 gecelik tarih aralığı sunucuda doğrulanır. JPY gecelik fiyat tam sayı decimal'dır. İstemcinin TotalPrice, Status ve CreatedDate değerlerine güvenilmez.
Hold fiyatı snapshot olarak tutar. Commit aynı token ve kullanıcı için idempotenttir: ikinci istek aynı rezervasyon ID'sini alır. Token başka kullanıcıya aitse işlem reddedilir.

## Projeksiyon ve kurtarma
Rezervasyon snapshot'ı takvim belgesinde atomik olarak oluşur. Ardından mevcut Reservations koleksiyonuna yazılır. İki belge arasında transaction yoktur. Aktarım kesilirse 30 saniyelik BookingReconciliationWorker snapshot'tan tekrar aktarır. Kullanıcı aynı hold token'ı ile commit'i yeniden deneyebilir.
ProjectionRevision eski bir aktarımın daha yeni Cancelled durumunu ezmesini engeller. Müsaitlik sorguları projeksiyona değil takvime bakar.
Bir ağ timeout'u işlemin kesin başarısız olduğu anlamına gelmez; aynı token ile yeniden deneme gerekir.

## Durum ve iptal
Pending → Confirmed/Cancelled; Confirmed → Completed/Cancelled. Gelecekte biten konaklama Completed yapılamaz. Doğrudan geçmiş kayıt silme yerine Cancelled kullanılır.
İptal talebi Pending → Approving → Approved veya Pending → Rejected. Approving ara durumu yalnız iptal iş akışına aittir. Rezervasyon iptali ve deterministik Refund _id'si tekrar denenebilir. İade Pending → Simulated/Rejected; gerçek ödeme servisi çağrısı yoktur.

## Sınırlar
- Tek takvimde en fazla 1000 entry; 16 MB belge sınırından önce kontrollü bakım sınırı. Arşivleme sonraki tasarım işidir; sınırda yeni rezervasyon reddedilir.
- Uygulama dışından Reservations'a manuel ekleme müsaitlik garantisine dahil değildir. Başlangıç Reservations koleksiyonu boş olarak doğrulandı.
- Projeksiyonlar ve dashboard kısa süreli gecikmeli olabilir; müsaitlik otoritesi takvimdir.
- Yönetim ilişki kontrolleri MongoDB foreign key veya çok belgeli transaction garantisi sağlamaz.
- Yüksek hacimde takvim bölümlendirme/replica set ayrıca değerlendirilmelidir.

