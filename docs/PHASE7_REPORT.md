# KYO STAYS · Faz 7 denetimi

Yerel eğitim ve portföy sürümü. Uygulama, MongoDB sunucusu ve AirbnbDb bağlantı ayarları korunmuştur. Yazma testleri StayholmTestDb içinde geçici koleksiyonlarla yapıldı. Yayınlama, Git, gerçek ödeme, e-posta gönderimi ve yeni Gemini çağrısı yapılmadı.

## Sonuçlar

| Kontrol | Sonuç |
|---|---|
| .NET 9 temiz derleme | 0 hata. 134 uyarıdan 8 NU1903 kaldı. 123 CS8618 ve birer CS0105, CS0108, CS9113 düzeltildi. Uyarı bastırılmadı. |
| Kalıcı testler | Önceki 103 ve 8 yeni vaka. İlk koşuda 108 geçti, 3 yorum testi boş ObjectId nedeniyle başarısız oldu. Yorum kimliği doğrulamadan önce üretilince 111 geçti, 0 atlandı. |
| Yetki ve izolasyon | HTTP oturum, rol, aktiflik, CSRF, sahiplik, fazla alan gönderimi, token tüketimi ve oturum iptali testleri geçti. Yönetici rol, e-posta veya aktiflik değiştirince eski damga ve tokenlar artık geçersiz. |
| Rezervasyon | 20 eşzamanlı çakışan istekte tek kazanan. Sunucu fiyatı, takvim onarımı, eksik bildirim, okunma durumu, iptal ve simüle iade testleri geçti. |
| Belgeler | Chrome ile çok dilli PDF üretimi ve dosya imzası, ClosedXML ile XLSX hücre içerikleri ve formül koruması doğrulandı. Yönetici XLSX uç noktası dosya döndürdü. Her PDF sayfasının görsel dizgisi incelenmedi. |
| HANA ve posta | TR, EN, JA yanıtları sahte Gemini sağlayıcısı ile kontrol edildi. MongoDB fiyat ve takvim testleri gerçek test verisiyle geçti. 403, 429, 503 ve zaman aşımında tekrar çağrı yok. Outbox tek teslim sahipliği ve belirsiz teslim durumu taklit taşıyıcıyla doğrulandı. SMTP bağlantısı ve canlı model erişimi yeniden sınanmadı. |

## Chrome

- 86 rota ve form durumu Türkçede 1366, 820 ve 390 pikselde tarandı. İngilizce ve Japonca mobil genişlikte tekrarlandı. İlk taramada rezervasyon ve yorum tablolarında sayfayı taşıran mutlak konumlu etiketler tablo içinde sınırlandı. Son taramada sayfa taşması, yinelenen kimlik, eksik POST antiforgery alanı, yakalanan JS hatası veya yerel HTTP hata yanıtı görülmedi. Üç dilde sabit Razor çeviri anahtarları test edildi.
- Yönetici ve üye girişi, misafir sayacı, tablo araması, mobil filtre, favori, karşılaştırma, rezervasyon, iptal talebi, onay, iade simülasyonu ve iptal listesi denendi. Yorum düzenleme ve yönetim listesinde bulma, iletişim mesajı, Japonca ve para birimi tercihi, açık/koyu tema kalıcılığı ve hero geçişi de geçti.
- Tarama azaltılmış hareketle yapıldı. Normal hareketle mobil slayt geçişi ayrıca denendi. Yerel ana sayfada tek örnek yükleme 160 ms. Harici ağ engellendi, hava ve kur isteği taklit edildi. Bu değer genel hız ölçütü değildir. 200 JPG için 400 WebP türevi mevcut. Liste görsellerinde gecikmeli yükleme ve entegrasyonlarda önbellek kontrol edildi.
- Kapsam sınırı olarak her düğmenin tüm kayıt durumları, her dilin tüm ekran ölçüleri, fiziksel cihazlar, Safari ve Firefox, ekran okuyucu, gerçek ağ, uzun süreli yük ve kare hızı doğrulanmadı. Küçük ekran görüntüsü incelemesi piksel düzeyinde kabul testi değildir.

## Güvenlik ve performans

Razor kodlama, kullanıcı kimliğine bağlı sorgular, rol kısıtları, tipli MongoDB filtreleri ve arama metni kaçışları incelendi. Dosya yükleme uç noktası bulunmadı. Görsel adresleri harici kaynaklara bağlanabilir. Bu çalışma bağımsız sızma testi değildir. HANA limiti kullanıcı veya IP başına dakikada 10 istek, zaman aşımı 22 saniye ve yanıt sınırı 1024 çıktı tokenı. Uygulama içi limit Google proje kotasını garanti etmez.

Takvim uzlaştırması her 30 saniyede her kaydı yeniden yazmaya çalışıyordu. Artık en fazla 500 kaydın sürümleri ve bildirim kimlikleri topluca okunuyor, eksikler onarılıyor. Tam takvim taraması sürüyor. Liste sorgularında toplu kimlik sorguları ve sözlük eşleştirmesi korundu.

Kaynakta yaygın anahtar, özel anahtar, kimlik bilgili MongoDB adresi ve yerel kullanıcı yolu kalıplarına rastlanmadı. .gitignore yerel ayarlar, sertifikalar, günlükler, yedekler ve derleme çıktılarını dışlıyor. Bu koruma daha önce izlemeye alınmış dosyaları temizlemez. Git geçmişi ve gelecekte paylaşılacak dosya kümesi incelenmedi. Paylaşımdan önce ayrıca kontrol edilmeli.

## Onay bekleyen riskler

NuGet doğrudan ve geçişli denetiminde beş farklı yüksek önem dereceli bildirim var. Uygulama ve testteki AutoMapper bildirimleri iki kez sayılıyor.

- AutoMapper 13.0.1 için [bildirim 1](https://github.com/advisories/GHSA-rvv3-g6hj-g44x), [bildirim 2](https://github.com/advisories/GHSA-gpwp-5797-mjff) ve [bildirim 3](https://github.com/advisories/GHSA-6vhm-j9h7-f9gh). Öncelik uygulama bağımlılığında. Düzeltme için ana sürüm, lisans ve eşleme uyumluluğu birlikte değerlendirilmeli.
- Yalnızca test projesinde geçişli [System.Net.Http 4.3.0](https://github.com/advisories/GHSA-7jgj-8wvc-jh57) ve [System.Text.RegularExpressions 4.3.0](https://github.com/advisories/GHSA-cmhx-cq75-c4mj). Üst bağımlılık zinciri üzerinden güncelleme değerlendirilmeli.
- [Microsoft destek tablosuna](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) göre .NET 9 desteği 10 Kasım 2026’da bitti. Güvenlik güncellemeleri için .NET 10 LTS önerilir. Paket ve framework değişikliği yapılmadı.

[Değiştirilen dosyalar ve gerekçeleri](ORIGINAL_CODE_CHANGES.md#faz-7)
