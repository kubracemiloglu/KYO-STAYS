# HANA · Canlı Gemini doğrulaması

Visual Studio User Secrets üzerinden gemini-3.5-flash-lite erişimi doğrulandı. Gemini.Parse ve Concierge.Ask gerçek servislerle çalıştı. Gemini yapılandırılmış JSON sağladı. Uygulama kullanıcı dilindeki sonuçları ve kartları üretti. AirbnbDb salt okunur kullanıldı.

| Dil | Sonuç |
|---|---|
| Türkçe | İki kişi, iki gece, Wi-Fi ve gecelik en çok 30.000 JPY. Dört ilanın fiyatı, toplamı, kapasitesi ve takvim müsaitliği eşleşti. |
| İngilizce | İki kişi, gecelik 50.000 JPY sınırı. Dört ryokan kategori ve fiyat kontrolünden geçti. Tarih olmadan müsaitlik sözü verilmedi. |
| Japonca | İki kişi için üç günlük gezi planı, üç bölge ve Japonca bütçe açıklaması üretildi. |

5 canlı istek içinde 3 HTTP 200 ve 2 HTTP 503 UNAVAILABLE görüldü. Başarısız iki istek ayrı ayrı tekrarlandığında başarılı oldu. Başarılı yanıtların bildirdiği toplam 1.412 token. Kalan kota ölçülmedi. Faturalandırma değişmedi.

14 hedefli test geçti. 429, 403, 503 ve kısa HttpClient zaman aşımı yerel olarak sınandı. Hatalı istek öneri üretmedi ve otomatik tekrarlanmadı. Geçici sağlayıcı hatası için uygulama kodu değiştirilmedi. Stayholm.Tests/PhaseFiveTests.cs içine dört hata senaryosu eklendi. Faz 7 başlatılmadı.
