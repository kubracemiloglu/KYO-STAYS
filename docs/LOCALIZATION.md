# Üç dil
Program.cs AddLocalization, AddViewLocalization, AddDataAnnotationsLocalization ve UseRequestLocalization kullanır. Desteklenen kültürler tr-TR, en-US, ja-JP; varsayılan tr-TR'dir.

Resources/SharedResource.*.resx menü, form, hata ve durum anahtarlarını içerir. Views/_ViewImports.cshtml içindeki T, IStringLocalizer<SharedResource>'tur. Dil formu POST ve antiforgery ile CultureController.Set'e gider. Yalnız izin verilen kültürler kabul edilir; dönüş adresi yerel olmalıdır.

Kültür cookie'si HttpOnly, SameSite=Lax ve HTTPS isteğinde Secure'dür. Öncelik cookie, ardından Accept-Language'dir. Nötr İngilizce kaynak tutarlı son fallback'tir.

Yönetilebilir kategori/konaklama çevirileri dictionary alanlarındadır. Seçilen kültürde içerik yoksa orijinal alan gösterilir; eski alanlar silinmez. Yorumlar orijinal dilinde tutulur.

JPY her dilde ¥ ile ve sıfır ondalıkla gösterilir; dil değişimi para birimini değiştirmez. Rezervasyon günleri Kyoto yerel günüdür. Japonca/Türkçe font tasarımı nihai UI fazında ayrıca doğrulanacaktır.


## Faz 2
Üyelik, token, kullanıcı paneli ve yeni Admin/public modüllerin metinleri aynı üç dil kaynaklarına eklendi. LocalizedBindingMessages sayı/eksik alan hatalarını; display metadata DTO alan adlarını yerelleştirir. Denenen hassas alan değeri mesaj içine kopyalanmaz.

Catalog Title/Body sözlükleri, SiteSettings metin değerlerinin Bodies çevirileri ve özel Admin bildirimlerinin Messages sözlükleri desteklenir. Yorum ve ileti mesajları orijinal dilinde kalır. Tercih kaydetmek kültür cookie'sini de günceller.

tools/phase2-translations.json ve Update-PhaseTwoResources.ps1 tekrar çalıştırılabilir kaynak güncelleme yardımcılarıdır. Literal view anahtarları ve üç kültür testleri geçmiştir. Japonca/Türkçe nihai font/taşma kontrolleri Faz 4/7'ye bırakılmıştır.

