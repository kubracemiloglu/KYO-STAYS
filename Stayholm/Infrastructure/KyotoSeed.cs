using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Entities;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
namespace Stayholm.Infrastructure;

public static partial class KyotoSeed
{
    static string Id(int group,int n)=> $"de003000{group:x8}{n:x8}";
    static Dictionary<string,string> L(string tr,string en,string ja)=>new(){["tr-TR"]=tr,["en-US"]=en,["ja-JP"]=ja};
    const string Tag="KyotoDemo-v1";
    public static async Task Run(IMongoDatabase db,string root,string prefix="")
    {
        if(db.DatabaseNamespace.DatabaseName!="AirbnbDb" && db.DatabaseNamespace.DatabaseName!="StayholmTestDb")throw new InvalidOperationException();
        var galleries=File.ReadAllLines(Path.Combine(root,"kyoto-gallery.txt")).Select(x=>x.Split(' ').ToList()).ToList();
        if(galleries.Count!=40||galleries.Any(g=>g.Distinct().Count()<5)||galleries.SelectMany(x=>x).Any(x=>!File.Exists(Path.Combine(root,"wwwroot",x.TrimStart('/')))))throw new InvalidDataException("Gallery");
        var state=db.GetCollection<BsonDocument>(prefix+"DemoSeeds");
        var anchor=await state.FindOneAndUpdateAsync(new BsonDocument("_id",Tag),Builders<BsonDocument>.Update.SetOnInsert("Day",BookingRules.TokyoToday.Ticks),new(){IsUpsert=true,ReturnDocument=ReturnDocument.After});
        var day=new DateTime(anchor["Day"].AsInt64,DateTimeKind.Utc);
        if(anchor.Contains("Complete")){await Audit();return;}
        async Task Audit(){
            foreach(var name in new[]{"Categories","Districts","Amenities","Attractions","TravelGuides","SiteContents","FAQs","AppUsers","BookingCalendars","Reservations","Reviews","Cancellations","Refunds","Houses"}){
                var c=db.GetCollection<BsonDocument>(prefix+name);
                var n=await c.CountDocumentsAsync(new BsonDocument("DemoSet",Tag));
                Console.WriteLine($"{name}: demo={n}, total={await c.CountDocumentsAsync(new BsonDocument())}");
            }
        }
        async Task Save<T>(string name,IEnumerable<T> rows)
        {
            var collection=db.GetCollection<BsonDocument>(prefix+name);
            var writes=rows.Select(row=>{
                var doc=row!.ToBsonDocument();
                var filter=new BsonDocument{{"_id",doc["_id"]},{"DemoSet",Tag}};
                doc.Remove("_id");
                return new UpdateOneModel<BsonDocument>(filter,new BsonDocument("$setOnInsert",doc)){IsUpsert=true};
            }).ToList();
            await collection.BulkWriteAsync(writes);
        }
        var categories="Machiya|Ryokan|Boutique Hotel|Luxury Villa|Modern Apartment|Guesthouse|Garden Retreat|Onsen Retreat".Split('|');
        var ja="町家 旅館 ブティックホテル 高級貸別荘 モダンアパート ゲストハウス 庭園の宿 温泉宿".Split();
        var tr="Machiya evi|Geleneksel ryokan|Butik otel|Lüks villa|Modern daire|Konukevi|Bahçe evi|Kaplıca evi".Split('|');
        await Save("Categories",categories.Select((x,i)=>new Category{CategoryId=Id(1,i),CategoryName=x,CategoryIcon="bi-house",LocalizedNames=L(tr[i],x,ja[i]),ImageUrl=galleries[i*5][0],IsActive=true,SortOrder=i+1}));
        await Save("Districts",Wards.Select((x,i)=>Doc<District>(2,i,x,x,"OfficialWard")));
        await Save("Amenities",Features.Select((x,i)=>Doc<Amenity>(3,i,x,x)));
        await Save("Attractions",Places.Select((x,i)=>Doc<Attraction>(4,i,x,PlaceBody(i),"",i/3)));
        await Save("TravelGuides",Enumerable.Range(0,20).Select(Guide));
        await Save("SiteContents",Enumerable.Range(0,10).Select(Route));
        await Save("FAQs",Questions.Select((x,i)=>Doc<FAQ>(7,i,x[0],x[1])));
        var users=Enumerable.Range(0,50).Select(i=>new AppUser{AppUserId=Id(8,i),Name="Demo",Surname=$"Tabi {i+1:00}",Email=$"TABI{i+1:00}@EXAMPLE.INVALID",Role="Customer",IsActive=false,CreatedDate=day.AddDays(-250),SecurityStamp=Guid.NewGuid().ToString()}).ToList();
        foreach(var u in users)u.PasswordHash=new PasswordHasher<AppUser>().HashPassword(u,Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        await Save("AppUsers",users);
        var houses=new List<House>();
        var bookings=new List<Reservation>();
        var reviews=new List<Review>();
        var cancellations=new List<Cancellation>();
        var refunds=new List<Refund>();
        for(int i=0;i<40;i++)
        {
            int c=i/5,d=(i*3+c/2)%10,k=i%5;
            var name="Sakura Kaede Tsuki Sora Yuki".Split()[k]+" "+categories[c]+" · "+Wards[d]["en-US"];
            var ids=new[]{0,1,2,3,4,5+c,13+k,18+c,26+k%4}.Distinct().ToArray();
            int beds=new[]{2,1,1,3,2,1,2,1}[c]+k/4;
            var h=new House{HouseId=Id(9,i),Title="Demo · "+name,City="Kyoto",District=Wards[d]["en-US"],DistrictId=Id(2,d),CategoryId=Id(1,c),
                PricePerNight=new[]{31000,38000,24500,82000,19000,9800,42000,54000}[c]+k*2100,GuestCapacity=beds*2,BedroomCount=beds,BathroomCount=beds>2?2:1,
                Amenities=ids.Select(j=>Features[j]["en-US"]).ToList(),AmenityIds=ids.Select(j=>Id(3,j)).ToList(),ImageUrls=galleries[i],IsActive=true,IsFeatured=k==0,CreatedDate=day.AddDays(-220)};
            h.LocalizedTitles=L(h.Title,h.Title,"デモ · "+name.Replace(categories[c],ja[c]).Replace(h.District,Wards[d]["ja-JP"]));
            var f=Features[13+k];
            h.LocalizedDescriptions=L($"{h.District} bölgesinde {beds} yatak odalı {tr[c]}. {Mood[c]["tr-TR"]} Ayrıca {f["tr-TR"].ToLowerInvariant()} mevcut.",
                $"A {beds}-bedroom {categories[c]} in {h.District}. {Mood[c]["en-US"]} Includes {f["en-US"].ToLowerInvariant()}.",
                $"{Wards[d]["ja-JP"]}の{ja[c]}。寝室は{beds}室。{Mood[c]["ja-JP"]}{f["ja-JP"]}もご用意しています。");
            h.Description=h.LocalizedDescriptions["en-US"];
            houses.Add(h);
        }
        for(int i=0;i<180;i++)
        {
            var h=houses[i%40];
            var user=users[i%50].AppUserId;
            var id=Id(10,i);
            var start=day.AddDays(i<150?-160+i:12+i-150);
            int nights=2+i%4;
            var created=i<150?start.AddDays(-12):day.AddDays(-6+i%5);
            var status=i<150?"Completed":i<165?"Cancelled":i<175?"Confirmed":"Pending";
            StatusHistoryEntry Event(string s,DateTime t)=>new(){ActorId=s=="Pending"?user:"Demo",Status=s,AtUtc=t};
            var r=new Reservation{ReservationId=id,ReservationCode="KYO-"+id.ToUpperInvariant(),HouseId=h.HouseId,AppUserId=user,CheckInDate=start,CheckOutDate=start.AddDays(nights),GuestCount=1+i%h.GuestCapacity,PricePerNight=h.PricePerNight,TotalPrice=nights*h.PricePerNight,CreatedDate=created,Status=status,StatusHistory=[Event("Pending",created)]};
            if(status!="Pending")r.StatusHistory.Add(Event("Confirmed",created.AddHours(1)));
            if(status=="Completed"){
                r.StatusHistory.Add(Event(status,r.CheckOutDate.AddHours(3)));
                reviews.Add(new Review{ReviewId=Id(11,i),ReservationId=id,AppUserId=user,HouseId=h.HouseId,CreatedDate=r.CheckOutDate.AddHours(6),Status="Approved",Rating=i%7==0?3:i%3==0?4:5,IsVerifiedStay=true,Comment=Comment(i,h)});
            }
            if(status=="Cancelled"){
                var at=created.AddHours(4);
                r.StatusHistory.Add(Event(status,at.AddHours(1)));
                var amount=BookingRules.Refund(r.TotalPrice,start,at);
                cancellations.Add(new Cancellation{CancellationId=id,ReservationId=id,RequestedBy=user,Status="Approved",CreatedDate=at,Reason="Demo · Travel dates changed",RefundAmount=amount,History=[Event("Pending",at),Event("Approving",at.AddMinutes(30)),Event("Approved",at.AddMinutes(65))]});
                refunds.Add(new Refund{RefundId=id,ReservationId=id,CancellationId=id,Amount=amount,CreatedDate=at.AddMinutes(62),Status="Simulated"});
            }
            r.ProjectionRevision=r.StatusHistory.Count;
            bookings.Add(r);
        }
        await Save("BookingCalendars",bookings.GroupBy(r=>r.HouseId).Select(g=>new BookingCalendar{HouseId=g.Key,Version=1,Entries=g.Select(r=>new BookingSlot{Reservation=r,Projected=true,Hold=new ReservationHold{HoldId=r.ReservationId,HouseId=g.Key,AppUserId=r.AppUserId,CheckIn=r.CheckInDate,CheckOut=r.CheckOutDate,Guests=r.GuestCount,PricePerNight=r.PricePerNight,TotalPrice=r.TotalPrice,ExpiresAtUtc=r.CreatedDate.AddMinutes(14),ReservationId=r.ReservationId}}).ToList()}));
        await Save("Reservations",bookings);
        await Save("Reviews",reviews);
        await Save("Cancellations",cancellations);
        await Save("Refunds",refunds);
        foreach(var h in houses){
            var scores=reviews.Where(x=>x.HouseId==h.HouseId).ToList();
            h.ReviewCount=scores.Count;h.Rating=scores.Average(x=>x.Rating);
        }
        await Save("Houses",houses);
        await Audit();
        await state.UpdateOneAsync(new BsonDocument("_id",Tag),Builders<BsonDocument>.Update.Set("Complete",true));
    }
}

