using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Entities;
using Stayholm.Infrastructure;
namespace Stayholm.Services.Concrete;
public partial class CategoryService
{
    private static void ValidateCategory(string name,string icon)
    {
        if(string.IsNullOrWhiteSpace(name)||name.Length>120||string.IsNullOrWhiteSpace(icon)||icon.Length>100)throw new DomainException("InvalidForm");
    }
}
public partial class HouseService
{
    private async Task ValidateHouse(House house)
    {
        if(!await _db.Collection<Category>(_db.Settings.CategoryCollectionName).Find(x=>x.CategoryId==house.CategoryId && x.IsActive).AnyAsync())throw new DomainException("InvalidReference");
        if(house.PricePerNight<=0||house.PricePerNight!=decimal.Truncate(house.PricePerNight))throw new DomainException("InvalidPrice");
        if(house.GuestCapacity<1||house.GuestCapacity>50||house.PublicationStatus is not ("Published" or "Draft" or "Inactive"))throw new DomainException("InvalidForm");
        house.ImageUrls=(house.ImageUrls??[]).Where(x=>!string.IsNullOrWhiteSpace(x)).ToList(); house.Amenities=(house.Amenities??[]).Where(x=>!string.IsNullOrWhiteSpace(x)).ToList();
        if(house.ImageUrls.Count>20||house.ImageUrls.Any(url=>!SafeImage.IsAllowed(url)))throw new DomainException("InvalidImage");
        if(house.DistrictId!=null)
        {
            MemberSecurity.Id(house.DistrictId);
            var district=await _db.Collection<District>(_phaseTwo.Collection("Districts")).Find(x=>x.Id==house.DistrictId&&x.IsActive).FirstOrDefaultAsync()??throw new DomainException("InvalidReference");
            house.District=district.Title;
        }
        house.AmenityIds=(house.AmenityIds??[]).Distinct().ToList();
        if(house.AmenityIds.Count>100||house.AmenityIds.Any(x=>!MongoDB.Bson.ObjectId.TryParse(x,out _)))throw new DomainException("InvalidReference");
        if(house.AmenityIds.Count>0)
        {
            var amenities=await _db.Collection<Amenity>(_phaseTwo.Collection("Amenities")).Find(Builders<Amenity>.Filter.In(x=>x.Id,house.AmenityIds)&Builders<Amenity>.Filter.Eq(x=>x.IsActive,true)).ToListAsync();
            if(amenities.Count!=house.AmenityIds.Count)throw new DomainException("InvalidReference");
            house.Amenities=amenities.Select(x=>x.Title).ToList();
        }
    }
}
public partial class ReviewService
{
    private async Task ValidateReview(Review review)
    {
        if(review.Rating<1||review.Rating>5||string.IsNullOrWhiteSpace(review.Comment)||review.Comment.Length<10||review.Comment.Length>1000)throw new DomainException("InvalidForm");
        var reservation=await _db.Collection<Reservation>(_db.Settings.ReservationCollectionName).Find(x=>x.ReservationId==review.ReservationId && x.HouseId==review.HouseId && x.AppUserId==review.AppUserId && x.Status=="Completed").FirstOrDefaultAsync();
        if(reservation==null)throw new DomainException("ReviewRequiresStay");
        review.IsVerifiedStay=true;
        if(await _reviewCollection.Find(x=>x.ReservationId==review.ReservationId && x.ReviewId!=review.ReviewId).AnyAsync())throw new DomainException("ReviewExists");
    }
    public async Task ModerateAsync(string id,string status,string? reply)
    {
        var current=await _reviewCollection.Find(x=>x.ReviewId==id).FirstOrDefaultAsync()??throw new DomainException("NotFound");
        await ModerateVersionedAsync(id,status,reply,current.ReviewVersion);
    }
    public async Task ModerateVersionedAsync(string id,string status,string? reply,long version)
    {
        _db.EnsureWritable();
        if(status is not ("Approved" or "Rejected" or "Hidden" or "Pending") || reply?.Length>1000)throw new DomainException("InvalidForm");
        var b=Builders<Review>.Filter;var filter=b.Eq(x=>x.ReviewId,id)&(version==0?b.Eq(x=>x.ReviewVersion,0)|b.Exists("ReviewVersion",false):b.Eq(x=>x.ReviewVersion,version));
        if((await _reviewCollection.UpdateOneAsync(filter,Builders<Review>.Update.Set(x=>x.Status,status).Set(x=>x.AdminReply,reply).Inc(x=>x.ReviewVersion,1))).MatchedCount==0)throw new DomainException("ConcurrentChange");
    }
}
