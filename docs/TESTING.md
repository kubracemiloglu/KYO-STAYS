# Test stratejisi ve kayıt
Komutlar:
- dotnet build Stayholm.sln --no-restore
- dotnet test Stayholm.Tests/Stayholm.Tests.csproj --no-restore --logger "trx;LogFileName=phase1-tests.trx" --results-directory artifacts/test-results

Testler yalnız StayholmTestDb'ye bağlanır. Her test fixture rastgele koleksiyon öneki kullanır. Cleanup yalnız aynı öneki taşıyan test koleksiyonlarını siler; DropDatabase kullanılmaz. MongoDB erişilemiyorsa entegrasyon testleri atlanmaz, başarısız olur.

Kapsam: yarı açık tarih aralıkları; fiyat/kapasite; durum geçişleri; paralel hold; farklı istemciler; paralel idempotent commit; hold expiry/Pending ayrımı; cancellation/refund idempotency; projection recovery; parola hash'i; unique e-posta; kategori/konaklama CRUD; bilinmeyen BSON alanının korunması; onaylı yorumlar; batch ilişkiler; fiyat/kategori/kapasite/tarih filtreleri; üç dil kaynakları; HTTP auth/CSRF/rol ve ekran akışları.

Başlangıç build: 139 uyarı, 0 hata. İlk yeni paket çakışması CS0433 ile doğrulandı; onaylı eski Core referansı kaldırıldı. İlk 38 test geçti. HTTP testindeki Windows EventLog ve form validasyonu hataları düzeltildi. Kaynak XML güncellemesinde oluşan resx namespace hatası düzeltildi. Bu ara başarısızlıklar gizlenmedi.

Güncel sonuçlar PHASE1_REPORT.md ve artifacts/test-results TRX dosyasında tutulur. Build, otomatik fonksiyonel test ve manuel tarayıcı doğrulaması ayrı raporlanır. Faz 3 demo verisi veya mevcut AirbnbDb test fixture olarak kullanılmaz.


## Faz 2 son sonuç
Faz 1 başlangıç regresyonu: 46/46. Son toplam: 87/87; 41 yeni senaryo. 0 başarısız, 0 atlanan. Son tam build 0 hata, 129 uyarı; uyarılar bastırılmadı.

Yeni test dosyaları: PhaseTwoFixture, MembershipSecurityTests, MemberPrivacyTests, CatalogEngagementTests, PhaseTwoHttpTests. Kanıtlar artifacts/phase2/final-build.log, final-tests.log ve phase2-final.trx. Ara sonuçlar 46, 67, 80, 82, 85, 86 ve son 87 testlik çalışmaları içerir; yeni kapsam eklendikçe genişletildi. Bu fazdaki tamamlanmış test çalışmalarında başarısız senaryo bulunmadı.

Testler yalnız StayholmTestDb ve rastgele prefix'ler kullanır; gerçek AirbnbDb kayıtları üzerinde işlevsel test yapılmaz. Gerçek SMTP gönderimi yapılmaz. Fake e-posta servisi yalnız test assembly'sindedir; uygulamada token açığa çıkaran debug endpoint'i yoktur. HTTP token testleri kısmen TestDb fixture'ında hazırlanan bağlantıları kullanır; servis testleri gerçek token üretim/tüketimini doğrular.

Kullanıcının kararıyla Faz 2'de manuel tarayıcı testi yapılmadı; kapsamlı manuel kullanıcı kontrolü Faz 7'ye bırakıldı.

