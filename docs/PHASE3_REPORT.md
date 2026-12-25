# Faz 3 teslimi

AirbnbDb üzerinde iki çalıştırmada da aynı sayılar okundu. 8 demo kategori ve mevcut eğitim kategorisiyle toplam 9 kategori var. MongoDB bağlantısı ve servis ayarları korunmuştur.

| Veri | Demo sayısı |
|---|---:|
| İdari bölge / turistik nokta | 10 / 30 |
| İlan / olanak / yerel JPEG | 40 / 30 / 200 |
| Pasif kullanıcı / doğrulanmış konaklama yorumu | 50 / 150 |
| Takvim / rezervasyon | 40 / 180 |
| İptal / simüle iade | 15 / 15 |
| Kısa rehber / FAQ / örnek rota (SiteContents) | 20 / 20 / 10 |

100 rezervasyon hedefini aştım. Benzersiz ReservationId kuralı nedeniyle 150 yorum için 150 tamamlanmış konaklama gerekiyor. Ayrıca 15 iptal, 10 onaylı ve 5 bekleyen kayıt var. Hesaplar rastgele bağımsız parola özetleri ve .invalid adresleriyle kapalıdır. İlan, rehber, rota ve FAQ üç dillidir. Yorumlar üç dil arasında dağıtılmıştır.

## Kontrol

Yeniden derleme 0 hata ve 129 uyarı verdi. StayholmTestDb üzerinde 87 eski test ve 1 yeni bütünleşme testi geçti. Yeni test yeniden çalıştırmayı, düzenleme korumasını, sayıları, kullanıcı ve yorum ilişkilerini, tarih çakışmalarını, takvim eşliğini, fiyat ve iade tutarlarını, geniş tarih aralığında panel toplamlarını ve puan ortalamasını kontrol eder. Panelde rezervasyon sayısı oluşturma tarihine göre süzülür. Manuel ekran testleri Faz 7 kapsamındadır.

## Kaynaklar ve sınırlar

[Fotoğraf listesi](PHASE3_PHOTOS.md) · [Unsplash lisansı](https://unsplash.com/license). Ücretsiz fotoğraf sonuçlarından seçilen 200 farklı dosya açıldı, en küçük genişlik 1120 piksel. Seçim kaynak açıklamalarına dayanır. Galeriler tek bir gerçek mülkü belgelemiyor. Her karenin görsel uyumu ve üçüncü taraf hakları yayın öncesi gözden geçirilmeli.

Bölge ve yer araştırması için [Kyoto Travel](https://kyoto.travel/en/destinations/), [Higashiyama](https://kyoto.travel/en/itineraries/higashiyama-at-dawn/), [Kamigamo](https://kyoto.travel/en/getting-around/comfortable-access-to-kamigamo-kitayama/), [Tenryu-ji](https://kyoto.travel/en/destinations/tenryuji-temple/), [merkez](https://www.keihan.co.jp/travel/en/sightseeing/area/central-kyoto.html), [Higashi Hongan-ji](https://english.higashihonganji.or.jp/english_top/), [İmparatorluk Sarayı](https://kyoto-gosho.kunaicho.go.jp/en), [Katsura](https://kyoto-gosho.kunaicho.go.jp/en/katsura-rikyu/), [Bishamon-do](https://www.bishamon.or.jp/english/) kullanıldı. Rotalar örnektir. Her ayrıntı ayrı birincil kaynakla doğrulanmadı.

## Çalıştırma ve dosyalar

Proje kökünde `dotnet run --project Stayholm --no-launch-profile -- --seed-kyoto`. DemoSeeds ilk günü saklar. Sabit kimlik ve DemoSet=KyotoDemo-v1 ile $setOnInsert mevcut kayıtları korur. Standalone üzerinde toplu işlem tek transaction değildir. Kesinti sonrası aynı komutla devam edilir. Tamamlandığında yeniden çalıştırma sadece sayar, silinenleri geri getirmez ve tarihleri ileri taşımaz. .NET 9 destek riski ve AutoMapper NU1903 uyarıları sürüyor.

Değişenler Program.cs, Views/Shared/_Layout.cshtml ve docs/ORIGINAL_CODE_CHANGES.md. Eklenenler Infrastructure/KyotoSeed.cs, Infrastructure/KyotoContent.cs, kyoto-gallery.txt, wwwroot/kyoto/*.jpg, Stayholm.Tests/KyotoSeedTests.cs, docs/PHASE3_PHOTOS.md ve bu rapor. Ara indirmeler ve günlükler artifacts altında kaldı. Faz 4 başlatılmadı.
