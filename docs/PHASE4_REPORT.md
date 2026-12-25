# Faz 4 · Sakura Luxury

KYO STAYS için özgün SVG sakura amblemi, sinematik ana sayfa, tarih ve kişi araması, mobil filtreler, dokunmatik galeri, sabit rezervasyon bağlantısı, rehber ve üye ekranları hazırlandı. Yönetim ekranları ortak açık ve koyu tema kullanıyor. Chart.js aylık rezervasyon sayısını ve durum dağılımını DashboardModel üzerinden alıyor. HANA henüz hizmet vermiyor.

## Görsel kontrol

Chrome’da StayholmTestDb üzerinde [ana sayfa](screens/home.png), [mobil](screens/mobile.png), [detay](screens/detail.png), [açık](screens/admin.png) ve [koyu panel](screens/dark.png), [harita](screens/map.png) incelendi. Paneldeki 51 kullanıcıya geçici test yöneticisi dahildir. Boş grafikler ve taşan tutar düzeltildi. Üç dilde 390, 820 ve 1440 pikselde ana sayfa, keşif, detay, rehber, üye paneli, Dashboard ve ilan yönetiminde sayfa düzeyinde yatay taşma saptanmadı. Her alt form ayrı ayrı incelenmedi. Bu kontrol kapsamlı kabul testi değildir.

## Kaynaklar

[200 fotoğraf](PHASE3_PHOTOS.md) küçük önizlemelerle incelendi. İki kaplıca galerisinde kasaba kareleri sona alındı. Her JPEG için en fazla 560 ve 1200 piksel genişlikte iki WebP hazırlandı. Galeriler temsili, aynı yapıya ait oldukları doğrulanamaz. [Unsplash](https://unsplash.com/license) ek kareleri [ana manzara](https://images.unsplash.com/photo-1493976040374-85c8e12f0c0e), [gece](https://images.unsplash.com/photo-1788928809092-139581b3c949) ve [Gion](https://images.unsplash.com/photo-1786561210480-520b562833f1).

[Geoshape CODH/NII](https://geoshape.ex.nii.ac.jp/city/) 26101–26111 sınırları [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) kapsamında sadeleştirildi. Harita ilçe filtresini açar. 11 ilçeden 10’unda demo ilan var. Doğrulanmış ilan koordinatı yok. Yerel Cormorant Garamond, Manrope ve Chart.js lisansları wwwroot/brand altında.

Değişiklik listesi [eğitim kodları kaydında](ORIGINAL_CODE_CHANGES.md). Faz 5 başlatılmadı.
Derleme 0 hata ve 129 uyarı verdi. İlk koşuda Close çevirisi eksikti. SharedResource dosyaları düzeltildikten sonra 88 testin tamamı geçti. AutoMapper NU1903 uyarıları sürüyor.
