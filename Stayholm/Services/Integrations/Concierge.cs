using System.Globalization;
using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Driver;
using Microsoft.Extensions.Options;
using Stayholm.Settings;
using Stayholm.Services.Abstract;
using Stayholm.Infrastructure;
using Stayholm.Models;
using Stayholm.Dtos.HouseDtos;
namespace Stayholm.Services.Integrations;

public static class Words
{
    public static string L(string tr,string en,string ja)=>CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch{"tr"=>tr,"ja"=>ja,_=>en};
    public static string Tip(string topic)=>topic switch{
        "food"=>L("Nishiki’de mevsim ürünlerini deneyin. Alerjenleri satıcıyla doğrulayın.","Try seasonal produce at Nishiki. Check allergens with the vendor.","錦市場で旬の食材を。アレルギーはお店で確認してください。"),
        "culture"=>L("Tapınaklarda fotoğraf işaretlerine uyun. Gion’da özel yollara girmeyin.","Observe temple photography signs and stay off private lanes in Gion.","寺院の撮影規則を守り、祇園の私道には入らないでください。"),
        "transport"=>L("Uzak bölgeler arasında tren veya metro, son bölümde yürüyüş planlayın. Seferleri önceden kontrol edin.","Use rail or subway between districts and walk the last stretch. Check schedules first.","地区間は電車や地下鉄、最後は徒歩で。時刻表を事前に確認しましょう。"),
        "sakura" or "spring"=>L("Bahar için Filozofun Yolu’nu düşünün. Çiçeklenme tarihi değişir.","Consider the Philosopher’s Path in spring. Bloom dates vary.","春は哲学の道へ。開花日は年によって変わります。"),
        "summer"=>L("Yazın sabah erken çıkın, öğleyi müzeye ayırın.","Start early in summer and keep midday for museums.","夏は早朝に出発し、昼は博物館へ。"),
        "winter"=>L("Kışın kısa yürüyüşlerle çay molalarını birleştirin.","Pair short winter walks with tea breaks.","冬は短い散歩とお茶の休憩を組み合わせましょう。"),
        "autumn"=>L("Sonbaharda Bishamon-do çevresinde yaprak renklerini izleyin.","Look for autumn leaves around Bishamon-do.","秋は毘沙門堂周辺の紅葉を楽しみましょう。"),
        "season"=>L("İlkbaharda sakura, sonbaharda akçaağaç rotalarını deneyin.","Try spring blossoms or autumn maple walks.","春は桜、秋は紅葉の散策がおすすめです。"),
        "platform" or "booking"=>L("İlanı açıp tarihleri kontrol edin. Geçici tutma onay değildir. Talepleri üye panelinden izleyin.","Check dates on the listing. A hold is temporary. Track requests under My trips.","宿の詳細で日程を確認し、予約状況はマイページでご確認ください。仮押さえは確定ではありません。"),
        _=>""
    };
}
public record StayCard(string Id,string Title,string Image,int Capacity,decimal Night,decimal? Total,string Ward,string[] Amenities);
public class HanaTurn
{
    public string Id {get;set;}=ObjectId.GenerateNewId().ToString();
    public string Owner {get;set;}="";
    public string Thread {get;set;}="";
    public string Question {get;set;}="";
    public string Answer {get;set;}="";
    public string Plan {get;set;}="";
    public string[] Districts {get;set;}=[];
    public string Filters {get;set;}="";
    public DateTime Created {get;set;}=DateTime.UtcNow;
    public long Version {get;set;}
    public bool Saved {get;set;}
}
public class HanaHistory(MongoContext db,IOptions<PhaseTwoOptions> options)
{
    IMongoCollection<HanaTurn> Rows=>db.Collection<HanaTurn>(options.Value.Collection("HanaTurns"));
    public async Task<List<HanaTurn>> List(string owner){
        var saved=await Rows.Find(x=>x.Owner==owner&&x.Saved).SortByDescending(x=>x.Created).ToListAsync();
        var recent=await Rows.Find(x=>x.Owner==owner&&!x.Saved).SortByDescending(x=>x.Created).Limit(60).ToListAsync();
        return saved.Concat(recent).OrderByDescending(x=>x.Created).ToList();
    }
    public Task<HanaTurn> Get(string owner,string id)=>Rows.Find(x=>x.Owner==owner&&x.Id==id).FirstOrDefaultAsync();
    public Task<HanaTurn> Recent(string owner,string thread)=>Rows.Find(x=>x.Owner==owner&&x.Thread==thread).SortByDescending(x=>x.Created).FirstOrDefaultAsync();
    public Task Add(HanaTurn turn){db.EnsureWritable();return Rows.InsertOneAsync(turn);}
    public async Task<bool> Save(string owner,string id,long version,string plan){
        db.EnsureWritable();
        if(string.IsNullOrWhiteSpace(plan)||plan.Length>8000)return false;
        return (await Rows.UpdateOneAsync(x=>x.Owner==owner&&x.Id==id&&x.Version==version&&x.Plan!="",Builders<HanaTurn>.Update.Set(x=>x.Plan,plan.Trim()).Set(x=>x.Saved,true).Inc(x=>x.Version,1))).ModifiedCount==1;
    }
}
public class Concierge(IPhaseOneQueryService query,ICatalogService catalog,Gemini ai)
{
    public static bool Valid(Intent i){
        if(!Gemini.Topics.Contains(i.Topic)||i.Topic=="unsupported"||i.Days is <0 or >10||i.Guests is <0 or >50||i.Budget is <0 or >100000000||i.Amenities is not {Length:<=10}||i.Scope is not ("nightly" or "total" or "")||i.Pace is not ("slow" or "normal" or "fast" or "")||i.Interest is not ("culture" or "food" or "nature" or "")||i.Season is not ("spring" or "summer" or "winter" or "autumn" or ""))return false;
        if(i.Arrival==""&&i.Departure=="")return i.Scope!="total"||i.Days>1||i.Budget==0;
        return DateTime.TryParseExact(i.Arrival,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var a)&&DateTime.TryParseExact(i.Departure,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var b)&&a>=BookingRules.TokyoToday&&(b-a).Days is >=1 and <=90;
    }
    public async Task<(HanaTurn Turn,StayCard[] Cards)?> Ask(string text,string previous,CancellationToken ct)
    {
        var wards=(await catalog.ListAsync("districts",1,true)).Items;
        var amenities=(await catalog.ListAsync("amenities",1,true)).Items;
        var categories=(await query.SearchAsync(new())).Categories;
        var context=JsonSerializer.Serialize(new{wards=wards.Select(w=>w.Title),amenities=amenities.Select(x=>x.Title),categories=categories.Select(x=>x.CategoryName),previous});
        var i=await ai.Parse(text,context,ct);
        if(i==null)return null;
        if(!Valid(i)||i.Ward!=""&&!wards.Any(w=>w.Title==i.Ward)||i.Category!=""&&!categories.Any(c=>c.CategoryName==i.Category)||i.Amenities.Any(a=>!amenities.Any(x=>x.Title==a)))throw new DomainException("InvalidForm");
        var turn=new HanaTurn{Question=text,Filters=JsonSerializer.Serialize(i)};
        var cards=new List<StayCard>();
        var lines=new List<string>{Words.Tip(i.Topic),Words.Tip(i.Season)};
        var dated=i.Arrival!="";
        var search=new HouseSearchModel{District=i.Ward,CategoryId=categories.FirstOrDefault(c=>c.CategoryName==i.Category)?.CategoryId,Guests=Math.Max(i.Guests,1)};
        if(dated){search.CheckIn=DateTime.ParseExact(i.Arrival,"yyyy-MM-dd",CultureInfo.InvariantCulture);search.CheckOut=DateTime.ParseExact(i.Departure,"yyyy-MM-dd",CultureInfo.InvariantCulture);}
        int nights=dated?(search.CheckOut!.Value-search.CheckIn!.Value).Days:Math.Max(1,i.Days-1);
        if(i.Budget>0)search.MaxPrice=i.Scope=="total"?i.Budget/nights:i.Budget;
        if(i.Topic is "stay" or "compare" or "budget" or "trip"){
            var matches=new List<ResultHouseDto>();
            for(int page=1;page<=10;page++){
                search.Page=page;
                var result=await query.SearchAsync(search);
                matches.AddRange(result.Houses.Where(h=>i.Amenities.All(a=>h.Amenities.Contains(a))));
                if(page*result.PageSize>=result.Total)break;
            }
            cards=matches.OrderBy(h=>h.PricePerNight).Take(4).Select(h=>new StayCard(h.HouseId,LocalizedText.Get(h.Title,h.LocalizedTitles),StayPhoto.Url(StayPhoto.Order(h.ImageUrls).FirstOrDefault()),h.GuestCapacity,h.PricePerNight,dated?h.PricePerNight*nights:null,h.District,h.Amenities.ToArray())).ToList();
            lines.Add(cards.Count==0?Words.L("Eşleşen ilan yok.","No matching stays.","該当する宿はありません。"):dated?i.Arrival+" → "+i.Departure+" · "+Words.L("Anlık sorgu, rezervasyon değil.","Availability snapshot only.","検索時点の空室情報です。"):Words.L("Tarih seçilmedi, müsaitlik kontrol edilmedi.","No dates, availability unchecked.","日付未指定のため空室未確認です。"));
        }
        if(i.Topic=="budget"&&cards.Count>0)lines.Add(Words.L("En düşük konaklama tutarı","Lowest matching stay","最安の宿泊費")+$" · {nights} × ¥{cards[0].Night:N0} = ¥{nights*cards[0].Night:N0}");
        if(i.Topic=="trip"){
            var places=(await catalog.ListAsync("attractions",1,true)).Items;
            var groups=places.GroupBy(p=>p.DistrictId).Select(g=>new{ward=wards.FirstOrDefault(w=>w.Id==g.Key),spots=g.ToList()}).Where(g=>g.ward!=null)
                .OrderByDescending(g=>g.ward!.Title==i.Ward).ThenByDescending(g=>(i.Interest switch{"food"=>"Nakagyo Shimogyo","nature"=>"Ukyo Nishikyo Yamashina","culture"=>"Higashiyama Kita",_=>""}).Contains(g.ward!.Title)).Take(i.Days>0?i.Days:dated?Math.Min(10,nights+1):3).ToArray();
            if(groups.Length==0)throw new DomainException("NotFound");
            turn.Districts=groups.Select(g=>g.ward!.Title).ToArray();
            var route=groups.Select((g,n)=>$"{n+1}. {LocalizedText.Get(g.ward!.Title,g.ward.Titles)} · "+string.Join(" → ",g.spots.Take(i.Pace=="slow"?1:i.Pace=="fast"?3:2).Select(p=>LocalizedText.Get(p.Title,p.Titles))));
            var guest=Math.Max(1,i.Guests);
            var estimate=groups.Length*guest*(i.Pace=="fast"?5500:3800);
            turn.Plan=string.Join("\n",route)+"\n"+Words.Tip("transport")+"\n"+Words.Tip(i.Interest=="nature"?"season":i.Interest)+"\n"+Words.Tip(i.Season)+"\n"+Words.L("Yemek ve ulaşım için örnek bütçe, konaklama hariç","Illustrative food and transit budget, lodging excluded","食費・交通費の目安（宿泊費別）")+$" · {guest} × {groups.Length} · ¥{estimate:N0}";
            if(i.Budget>0)turn.Plan+="\n"+Words.L("Konaklama sınırı","Lodging limit","宿泊費上限")+$" ¥{search.MaxPrice:N0} / "+Words.L("gece","night","泊");
        }
        turn.Answer=string.Join("\n",lines.Where(s=>s.Length>0).Distinct());
        return(turn,cards.ToArray());
    }
}
