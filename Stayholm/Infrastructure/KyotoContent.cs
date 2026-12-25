using Stayholm.Entities;
using MYAcademy_AirbnbProject.Entities;
namespace Stayholm.Infrastructure;
public static partial class KyotoSeed
{
    static Dictionary<string,string>[] Rows(string s)=>s.Split('|').Select(x=>{
        var a=x.Split('/');
        return L(a[0],a[^2],a[^1]);
    }).ToArray();
    static readonly Dictionary<string,string>[] Wards=Rows("Higashiyama/東山区|Sakyo/左京区|Kita/北区|Ukyo/右京区|Nakagyo/中京区|Shimogyo/下京区|Fushimi/伏見区|Kamigyo/上京区|Nishikyo/西京区|Yamashina/山科区");
    static readonly Dictionary<string,string>[] Places=Rows("Kiyomizu-dera/清水寺|Yasaka Jinja/八坂神社|Chion-in/知恩院|Ginkaku-ji/銀閣寺|Nanzen-ji/南禅寺|Heian Jingu/平安神宮|Kinkaku-ji/金閣寺|Daitoku-ji/大徳寺|Kamigamo Jinja/上賀茂神社|Tenryu-ji/天龍寺|Ryoan-ji/龍安寺|Ninna-ji/仁和寺|Nijo Castle/二条城|Nishiki Market/錦市場|Kyoto International Manga Museum/京都国際マンガミュージアム|Higashi Hongan-ji/東本願寺|Nishi Hongan-ji/西本願寺|Kyoto Tower/京都タワー|Fushimi Inari Taisha/伏見稲荷大社|Daigo-ji/醍醐寺|Teradaya/寺田屋|Kyoto Imperial Palace/京都御所|Kitano Tenmangu/北野天満宮|Seimei Jinja/晴明神社|Katsura Imperial Villa/桂離宮|Saiho-ji/西芳寺|Matsunoo Taisha/松尾大社|Bishamon-do/毘沙門堂|Kaju-ji/勧修寺|Zuishin-in/随心院");
    static readonly Dictionary<string,string>[] Features=Rows("Wi-Fi/Wi-Fi/Wi-Fi|Klima/Air conditioning/冷房|Isıtma/Heating/暖房|Havlu/Towels/タオル|Çay seti/Tea set/茶器|Tatami/Tatami/畳|Yukata/Yukata/浴衣|Resepsiyon/Reception/フロント|Yemek odası/Dining room/ダイニング|Mutfak/Kitchen/キッチン|Ortak salon/Shared lounge/共用ラウンジ|Bahçe/Garden/庭園|Kaplıca/Hot spring/温泉|Okuma lambası/Reading lamp/読書灯|Kahve makinesi/Coffee machine/コーヒーメーカー|Kasa/Safe/金庫|Çalışma masası/Desk/机|Bebek yatağı/Cot/ベビーベッド|Futon/Futon/布団|Kahvaltı/Breakfast/朝食|Minibar/Minibar/ミニバー|Özel giriş/Private entrance/専用玄関|Çamaşır makinesi/Washer/洗濯機|Bagaj dolabı/Luggage locker/ロッカー|Teras/Terrace/テラス|Bornoz/Bathrobe/バスローブ|Ütü/Iron/アイロン|Kurutucu/Hair dryer/ドライヤー|Buzdolabı/Fridge/冷蔵庫|Terlik/Slippers/スリッパ");
    static readonly Dictionary<string,string>[] Mood=Rows("Gece futonları tatami üzerine serin./Unroll the futons on tatami at dusk./夜は畳に布団を敷いて。|Kahvaltıdan önce yukatanızla çay için./Enjoy tea in your yukata before breakfast./朝食前に浴衣でお茶を。|Geç dönüşlerde resepsiyondan destek alın./Ask reception about a late return./遅いお戻りはフロントにご相談ください。|Özel girişten geçip geniş sofrada buluşun./Come home through a private entrance and gather for dinner./専用玄関から入り食卓を囲めます。|Pazar alışverişinizi mutfakta akşam yemeğine dönüştürün./Cook your market finds and catch up on laundry./市場の食材で料理し洗濯もできます。|Ortak salonda diğer gezginlerle tanışın./Meet other travellers in the shared lounge./共用ラウンジで旅人と交流を。|Terasta bahçeye karşı çay molası verin./Take tea on the terrace overlooking the garden./庭を望むテラスでお茶を。|Yürüyüşün ardından kaplıcada dinlenin./Ease tired feet in the thermal bath after a long walk./散策の後は温泉でひと休み。");
    static T Doc<T>(int group,int i,Dictionary<string,string> title,Dictionary<string,string> body,string kind="",int? district=null) where T:CatalogDocument,new()
        =>new(){Id=Id(group,i),Title=title["en-US"],Titles=title,Body=body["en-US"],Bodies=body,Kind=kind,SortOrder=i+1,DistrictId=district.HasValue?Id(2,district.Value):null};
    static readonly Dictionary<string,string>[] Themes=Rows("Ahşap teras/Wooden terrace/木造舞台|Fenerler/Lanterns/提灯|Sanmon kapısı/Sanmon gate/三門|Kum bahçesi/Sand garden/砂庭|Su kemeri/Aqueduct/水路閣|Vermilyon kapılar/Vermilion gates/朱色の門|Altın köşk/Golden pavilion/金閣|Zen bahçeleri/Zen gardens/禅庭|Kum konileri/Sand cones/立砂|Gölet bahçesi/Pond garden/池泉庭園|Taş bahçesi/Rock garden/石庭|Pagoda/Pagoda/五重塔|Ninomaru Sarayı/Ninomaru Palace/二の丸御殿|Mevsim lezzetleri/Seasonal foods/旬の食材|Manga koleksiyonu/Manga collection/マンガ資料|Ahşap salonlar/Timber halls/木造の御堂|Karamon kapısı/Karamon gate/唐門|Kent panoraması/City panorama/市街の眺望|Torii geçitleri/Torii paths/鳥居の道|Beş katlı pagoda/Five-storey pagoda/五重塔|Tarihî han/Historic inn/歴史ある旅館|Saray mimarisi/Palace architecture/御所建築|Erik ağaçları/Plum trees/梅|Yıldız motifleri/Star motifs/星の文様|Bahçe mimarisi/Garden design/庭園設計|Yosun bahçesi/Moss garden/苔庭|Kutsal kaynak/Sacred spring/霊泉|Sonbahar renkleri/Autumn colours/紅葉|Bahçe göleti/Garden pond/庭池|Ono no Komachi anlatıları/Ono no Komachi legends/小野小町伝説");
    static Dictionary<string,string> PlaceBody(int i)=>Wards[i/3].ToDictionary(x=>x.Key,x=>x.Value+" · "+Themes[i][x.Key]);
    static TravelGuide Guide(int i){
        int d=i/2,a=d*3+i%2,b=a+1;
        var titles=Wards[d].ToDictionary(x=>x.Key,x=>x.Value+" · "+Themes[a][x.Key]+" & "+Themes[b][x.Key]);
        string Pair(string l)=>Places[a][l]+" → "+Places[b][l];
        var body=L(Pair("tr-TR")+". "+Tips[d]["tr-TR"],Pair("en-US")+". "+Tips[d]["en-US"],Pair("ja-JP")+"。"+Tips[d]["ja-JP"]);
        return Doc<TravelGuide>(5,i,titles,body,"",d);
    }
    static SiteContent Route(int d){
        var titles=L(Wards[d]["tr-TR"]+" rotası",Wards[d]["en-US"]+" itinerary",Wards[d]["ja-JP"]+"のモデルコース");
        var body=titles.ToDictionary(x=>x.Key,x=>string.Join(" → ",Places.Skip(d*3).Take(3).Select(p=>p[x.Key]))+" · "+Tips[d][x.Key]);
        var item=Doc<SiteContent>(6,d,titles,body,"Itinerary");item.Key="KyotoRoute"+d;return item;
    }
    static readonly Dictionary<string,string>[] Tips=Rows("Yokuşlarda mola verin ve özel sokaklara girmeyin./Allow breaks on slopes and respect private lanes./坂道では休憩を取り私道には入らないでください。|Su kemeri çevresinde fotoğraf için geçişi açık tutun./Keep paths clear when photographing the aqueduct./水路閣では通路を塞がず撮影を。|Daitoku-ji içinde halka açık alt tapınakları önceden seçin./Choose open subtemples at Daitoku-ji before setting out./大徳寺の公開塔頭を事前に確認しましょう。|Taş bahçesini farklı açılardan sessizce izleyin./Sit quietly and compare angles on the rock garden./石庭は静かに視点を変えて楽しみましょう。|Nishiki’de tadım için dükkânın gösterdiği yerde durun./Eat samples where the Nishiki vendor indicates./錦市場では店の指定場所で試食を。|İki Hongan-ji için ayrı harita işaretleri kaydedin./Save separate map pins for the two Hongan-ji temples./東西の本願寺を別々に地図に登録しましょう。|Daigo-ji için ulaşımı ayrıca planlayın./Plan a separate transit leg for Daigo-ji./醍醐寺への交通手段も調べておきましょう。|Kitano’da erik mevsimini seyahatten önce kontrol edin./Check plum bloom updates before visiting Kitano./北野の梅の開花状況を確認しましょう。|Katsura ve Saiho-ji için ziyaret izni ve rezervasyonları ayrı kontrol edin./Check admission arrangements for Katsura and Saiho-ji separately./桂離宮と西芳寺はそれぞれ参観手続きを確認しましょう。|Kaju-ji göletinde fotoğraf için patikadan ayrılmayın./Keep to the paths around the pond at Kaju-ji./勧修寺の池では園路から撮影しましょう。");
    static readonly Dictionary<string,string>[][] Questions=("""
İlanlar gerçek mi?/Are listings real?/実在する宿ですか？|Hayır, ilanlar ve fotoğraflar temsilidir./No, listings and photos are illustrative./宿と写真はイメージです。
Fiyat birimi nedir?/Which currency applies?/通貨は？|Gecelik Japon yeni./Japanese yen per night./一泊あたり日本円です。
Kaç gece öderim?/How are nights counted?/泊数の計算は？|Çıkış günü sayılmaz./Departure day is excluded./出発日は含みません。
Tarih ne kadar tutulur?/How long is a hold?/仮押さえ期間は？|Varsayılan süre 15 dakika./The default is 15 minutes./初期設定は15分です。
Beklemede ne demek?/What does pending mean?/保留とは？|Yönetici onayı bekleniyor./Awaiting admin approval./管理者の承認待ちです。
Nereden iptal isterim?/Where can I request cancellation?/キャンセル申請は？|Panelde rezervasyon ayrıntısını açın./Open your trip details./予約詳細から申請します。
Gerçek iade var mı?/Are refunds real?/実際の返金は？|İadeler simülasyondur./Refunds are simulated./返金は模擬処理です。
Tam iade ne zaman?/When is a full refund calculated?/全額返金の条件は？|Girişten en az yedi gün önce./At least seven days before arrival./到着の7日以上前です。
Kim yorum yazabilir?/Who can review?/口コミを書ける人は？|Tamamlanan rezervasyonun sahibi./The owner of a completed booking./宿泊済みの予約者です。
Yorumum neden görünmüyor?/Why is my review hidden?/口コミが見えない理由は？|Düzenlemeler yeniden onaylanır./Edits require renewed approval./編集後は再承認が必要です。
Kaç evi karşılaştırabilirim?/Comparison limit?/比較上限は？|Dört ilan./Four listings./4件です。
Favorilerim nerede?/Where are favourites?/お気に入りは？|Giriş yapıp paneli açın./Sign in and open your dashboard./ログインしてマイページへ。
Parolamı nasıl değiştiririm?/How do I change my password?/パスワード変更は？|Güvenlik ekranına mevcut parolanızı girin./Use your current password in Security./セキュリティで現在のパスワードを入力します。
Oturumlar nasıl kapatılır?/How do I revoke sessions?/全端末からログアウトするには？|Güvenlikten tüm oturumları sonlandırın./Revoke all sessions under Security./セキュリティから全セッションを終了します。
E-posta geliyor mu?/Is mail delivered?/メールは届きますか？|Bu demoda iletiler kuyrukta bekler./Messages stay queued in this demo./デモでは送信待ちになります。
Dil seçenekleri neler?/Available languages?/対応言語は？|Türkçe, İngilizce ve Japonca./Turkish, English and Japanese./トルコ語、英語、日本語です。
Rotalar tur mu?/Are itineraries tours?/ツアーですか？|Bağımsız gezi önerileridir./They are self-guided suggestions./個人旅行の参考例です。
Tapınak saatleri nerede?/Where are temple hours?/拝観時間は？|Ziyaret öncesi resmî siteyi kontrol edin./Check the official site before visiting./訪問前に公式サイトをご確認ください。
Kapasiteyi aşabilir miyim?/Can I exceed capacity?/定員超過は？|Hayır, kişi sayısı kontrol edilir./No, guest counts are checked./人数制限があります。
Bildirimler nerede?/Where are alerts?/通知はどこですか？|Üye panelinde bildirimleri açın./Open Notifications in the member panel./マイページの通知をご覧ください。
""").Replace("\r","").Split('\n').Select(Rows).ToArray();
    static string Comment(int i,House h){
        string[] lines=["Çay molası için sakin bir köşe bulduk.","We made tea before heading out each morning.","散策の後のお茶が楽しみでした。","İkinci gün çevreyi yürüyerek keşfettik.","The towels were fresh and the room felt welcoming.","夜はゆっくり休めました。","Oda temizdi, daha fazla askı iyi olurdu.","We liked the lighting but missed extra shelving.","清潔でしたが収納がもう少し欲しかったです。"];
        var language=new[]{"tr-TR","en-US","ja-JP"}[i%3];
        var feature=Features[13+i%5][language];
        var detail=(i%3) switch {
            0=>$"{h.District} gezimizde {feature.ToLowerInvariant()} işimize yaradı.",
            1=>$"My favourite detail after {i%4+2} nights in {h.District} was the {feature.ToLowerInvariant()}.",
            _=>$"{Wards[Array.FindIndex(Wards,w=>w["en-US"]==h.District)]["ja-JP"]}での滞在中、{feature}が便利でした。"
        };
        return "Demo · "+detail+" "+lines[i%7==0?6+i%3:i%6];
    }
}

