# ID referansları ve N+1
Reservation.HouseId ve AppUserId, Review.HouseId/AppUserId/ReservationId, House.CategoryId ID referanslarıdır. Veritabanı foreign key zorlamaz; servislerde varlık ve aktiflik kontrolleri yapılır.

Yanlış yaklaşım: Her rezervasyon satırı için ayrı kullanıcı ve konaklama sorgusu. 100 rezervasyonda 201 sorguya kadar çıkar.

Kullanılan yaklaşım:
1. Rezervasyonları al.
2. Distinct kullanıcı ve konaklama ID'lerini çıkar.
3. Her koleksiyona bir $in sorgusu gönder; kullanıcıda yalnız ID/ad/soyad projection kullan.
4. Sonuçları Dictionary'ye dönüştür.
5. DTO'ların UserName ve HouseTitle alanlarını doldur.

PhaseOneQueryService.EnrichReservationsAsync, ReviewsAsync ve DashboardAsync bu yaklaşımı uygular. Eksik referanslarda sayfa çökmek yerine — gösterir. SQL JOIN ve $lookup yoktur. Konaklama araması filtreleme ve sayfalamayı MongoDB tarafında yapar.

