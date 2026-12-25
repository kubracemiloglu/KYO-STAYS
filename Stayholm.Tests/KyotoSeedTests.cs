using MongoDB.Driver;
using MongoDB.Bson;
using Stayholm.Infrastructure;
using Stayholm.Services.Concrete;
using MYAcademy_AirbnbProject.Entities;
using Xunit;
namespace Stayholm.Tests;
public class KyotoSeedTests
{
    [Fact]
    public async Task ReplayPreservesRecordsAndDashboardMatchesCalendar()
    {
        var f=new PhaseTwoFixture();
        var db=f.Db.Database;
        Assert.Equal("StayholmTestDb",db.DatabaseNamespace.DatabaseName);
        var root=Path.GetFullPath("../../../../Stayholm",AppContext.BaseDirectory);
        var p=f.Prefix;
        f.Settings.Value.AppUserCollectionName=p+"AppUsers";
        try{
            await KyotoSeed.Run(db,root,p);
            foreach(var (name,count) in new[]{("Categories",8),("Districts",10),("Amenities",30),("Attractions",30),("TravelGuides",20),("SiteContents",10),("FAQs",20),("Cancellations",15)})
                Assert.Equal(count,await db.GetCollection<BsonDocument>(p+name).CountDocumentsAsync(new BsonDocument("DemoSet","KyotoDemo-v1")));
            var houses=f.Db.Collection<House>(p+"Houses");
            await houses.UpdateOneAsync(x=>x.IsActive,Builders<House>.Update.Set(x=>x.Title,"Edited"));
            await KyotoSeed.Run(db,root,p);
            var hs=await houses.Find(_=>true).ToListAsync();
            Assert.Single(hs.Where(h=>h.Title=="Edited"));
            Assert.Equal(200,hs.SelectMany(h=>h.ImageUrls).Distinct().Count());
            var rs=await f.Db.Collection<Reservation>(p+"Reservations").Find(_=>true).ToListAsync();
            var users=await f.Db.Collection<AppUser>(p+"AppUsers").Find(_=>true).ToListAsync();
            Assert.Equal(50,users.Count);Assert.All(users,u=>Assert.False(u.IsActive));
            var calendars=await f.Db.Collection<BookingCalendar>(p+"BookingCalendars").Find(_=>true).ToListAsync();
            foreach(var r in rs){
                Assert.Contains(users,u=>u.AppUserId==r.AppUserId);
                var house=hs.Single(h=>h.HouseId==r.HouseId);
                Assert.Equal(house.PricePerNight*(r.CheckOutDate-r.CheckInDate).Days,r.TotalPrice);
                Assert.Equal(r.ToBsonDocument(),calendars.Single(c=>c.HouseId==r.HouseId).Entries.Single(e=>e.Reservation?.ReservationId==r.ReservationId).Reservation!.ToBsonDocument());
                Assert.DoesNotContain(rs,x=>x!=r&&x.HouseId==r.HouseId&&x.CheckInDate<r.CheckOutDate&&x.CheckOutDate>r.CheckInDate);
            }
            var reviews=await f.Db.Collection<Review>(p+"Reviews").Find(_=>true).ToListAsync();
            Assert.Equal(150,reviews.Select(x=>x.ReservationId).Distinct().Count());
            foreach(var v in reviews)Assert.Contains(rs,r=>r.ReservationId==v.ReservationId&&r.HouseId==v.HouseId&&r.AppUserId==v.AppUserId&&r.Status=="Completed"&&r.CheckOutDate<v.CreatedDate);
            var refunds=await f.Db.Collection<Refund>(p+"Refunds").Find(_=>true).ToListAsync();
            Assert.Equal(15,refunds.Count);
            foreach(var v in refunds)Assert.Contains(rs,r=>r.ReservationId==v.ReservationId&&r.Status=="Cancelled"&&r.TotalPrice==v.Amount);
            var stats=await new PhaseOneQueryService(f.Db,f.Mapper,f.ReservationOptions).DashboardAsync(BookingRules.TokyoToday.AddDays(-200),BookingRules.TokyoToday.AddDays(60));
            Assert.Equal(180,stats.Reservations);Assert.Equal(40,stats.Houses);Assert.Equal(50,stats.Users);
            Assert.Equal(rs.Where(r=>r.Status!="Cancelled").Sum(r=>r.TotalPrice),stats.ReservationAmount);
            Assert.Equal(reviews.Average(r=>r.Rating),stats.AverageRating);
        }finally{await f.DisposeAsync();}
    }
}

