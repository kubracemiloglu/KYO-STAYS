using AutoMapper;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using MYAcademy_StayholmProject.Services.Abstract;
using Stayholm.Dtos.HouseDtos;
using Stayholm.Dtos.MemberDtos;
using Stayholm.Dtos.ReservationDtos;
using Stayholm.Dtos.ReviewDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using Stayholm.Settings;
namespace Stayholm.Services.Concrete;
public sealed class MemberService(MongoContext db,IOptions<PhaseTwoOptions> options,IMapper mapper,IPhaseOneQueryService queries,IBookingService booking,IReviewService reviews) : IMemberService
{
    private IMongoCollection<AppUser> Users=>db.Collection<AppUser>(db.Settings.AppUserCollectionName);
    private IMongoCollection<Reservation> Reservations=>db.Collection<Reservation>(db.Settings.ReservationCollectionName);
    private IMongoCollection<Review> Reviews=>db.Collection<Review>(db.Settings.ReviewCollectionName);
    private IMongoCollection<Favorite> Favorites=>db.Collection<Favorite>(options.Value.Collection("Favorites"));
    private async Task<AppUser> Owner(string id)
    {
        MemberSecurity.Id(id);return await Users.Find(x=>x.AppUserId==id&&x.IsActive).Project(x=>new AppUser{AppUserId=x.AppUserId,Name=x.Name,Surname=x.Surname,ComparisonHouseIds=x.ComparisonHouseIds}).FirstOrDefaultAsync()??throw new DomainException("AccessDenied");
    }
    public async Task<MemberOverviewDto> OverviewAsync(string owner)
    {
        var user=await Owner(owner);var today=BookingRules.TokyoToday;
        return new MemberOverviewDto{Name=user.Name,Trips=await Reservations.CountDocumentsAsync(x=>x.AppUserId==owner),
            Upcoming=await Reservations.CountDocumentsAsync(x=>x.AppUserId==owner&&(x.Status=="Pending"||x.Status=="Confirmed")&&x.CheckOutDate>today),
            Favorites=await Favorites.CountDocumentsAsync(x=>x.AppUserId==owner),
            Unread=await db.Collection<Notification>(options.Value.Collection("Notifications")).CountDocumentsAsync(x=>x.AppUserId==owner&&x.ReadUtc==null)};
    }
    public async Task<MemberTripsDto> TripsAsync(string owner,string filter,int page=1)
    {
        await Owner(owner);if(page<1||page>10000||filter is not ("all" or "upcoming" or "past" or "cancelled"))throw new DomainException("InvalidForm");
        var b=Builders<Reservation>.Filter;var f=b.Eq(x=>x.AppUserId,owner);var today=BookingRules.TokyoToday;
        if(filter=="upcoming")f&=b.In(x=>x.Status,new[]{"Pending","Confirmed"})&b.Gt(x=>x.CheckOutDate,today);
        if(filter=="past")f&=b.Lte(x=>x.CheckOutDate,today)&b.Ne(x=>x.Status,"Cancelled");
        if(filter=="cancelled")f&=b.Eq(x=>x.Status,"Cancelled");
        var rows=await Reservations.Find(f).SortByDescending(x=>x.CheckInDate).Skip((page-1)*20).Limit(21).ToListAsync();
        var dtos=mapper.Map<List<ResultReservationDto>>(rows.Take(20).ToList());await queries.EnrichReservationsAsync(dtos);
        return new MemberTripsDto{Trips=dtos,Filter=filter,Page=page,HasNext=rows.Count>20};
    }
    public async Task<ResultReservationDto> TripAsync(string owner,string id)
    {
        await Owner(owner);MemberSecurity.Id(id);
        var row=await booking.FindAsync(id);
        if(row==null)row=await Reservations.Find(x=>x.ReservationId==id&&x.AppUserId==owner).FirstOrDefaultAsync();
        if(row==null||row.AppUserId!=owner)throw new DomainException("NotFound");
        var dto=mapper.Map<ResultReservationDto>(row);await queries.EnrichReservationsAsync([dto]);
        if (row.Status == "Completed")
            dto.ExistingReviewId = await Reviews.Find(x => x.ReservationId == id && x.AppUserId == owner)
                .Project(x => x.ReviewId).FirstOrDefaultAsync();
        return dto;
    }
    private async Task<List<ResultHouseDto>> VisibleHouses(IEnumerable<string> ids)
    {
        var keys=ids.Where(x=>ObjectId.TryParse(x,out _)).Distinct().ToArray();
        var categories=await db.Collection<Stayholm.Entities.Category>(db.Settings.CategoryCollectionName).Find(x=>x.IsActive).Project(x=>x.CategoryId).ToListAsync();
        var b=Builders<House>.Filter;var f=b.In(x=>x.HouseId,keys)&b.Eq(x=>x.IsActive,true)&b.In(x=>x.CategoryId,categories)&(b.Eq(x=>x.PublicationStatus,"Published")|b.Exists("PublicationStatus",false));
        var rows=mapper.Map<List<ResultHouseDto>>(await db.Collection<House>(db.Settings.HouseCollectionName).Find(f).SortBy(x=>x.Title).Limit(200).ToListAsync());
        var ratings=await Reviews.Find(Builders<Review>.Filter.In(x=>x.HouseId,rows.Select(x=>x.HouseId))&Builders<Review>.Filter.In(x=>x.Status,new[]{"Approved","published"})).Project(x=>new{x.HouseId,x.Rating}).ToListAsync();
        var groups=ratings.GroupBy(x=>x.HouseId).ToDictionary(x=>x.Key,x=>new{Average=x.Average(r=>r.Rating),Count=x.Count()});
        foreach(var row in rows){row.Rating=groups.GetValueOrDefault(row.HouseId)?.Average??0;row.ReviewCount=groups.GetValueOrDefault(row.HouseId)?.Count??0;}return rows;
    }
    public async Task<List<ResultHouseDto>> FavoritesAsync(string owner)
    {
        await Owner(owner);var ids=await Favorites.Find(x=>x.AppUserId==owner).SortByDescending(x=>x.CreatedUtc).Limit(200).Project(x=>x.HouseId).ToListAsync();return await VisibleHouses(ids);
    }
    public async Task SetFavoriteAsync(string owner,string houseId,bool add)
    {
        db.EnsureWritable();await Owner(owner);MemberSecurity.Id(houseId);
        if(!add){await Favorites.DeleteOneAsync(x=>x.FavoriteId==owner+":"+houseId&&x.AppUserId==owner);return;}
        if((await VisibleHouses([houseId])).Count==0)throw new DomainException("NotFound");
        var id=owner+":"+houseId;
        await Favorites.Indexes.CreateOneAsync(new CreateIndexModel<Favorite>(Builders<Favorite>.IndexKeys.Ascending(x=>x.AppUserId).Descending(x=>x.CreatedUtc)));
        try{await Favorites.UpdateOneAsync(x=>x.FavoriteId==id,Builders<Favorite>.Update.SetOnInsert(x=>x.AppUserId,owner).SetOnInsert(x=>x.HouseId,houseId).SetOnInsert(x=>x.CreatedUtc,DateTime.UtcNow),new UpdateOptions{IsUpsert=true});}
        catch(MongoWriteException ex)when(ex.WriteError.Category==ServerErrorCategory.DuplicateKey){}
    }
    public async Task<List<ResultHouseDto>> ComparisonAsync(string owner)=>await VisibleHouses((await Owner(owner)).ComparisonHouseIds??[]);
    public async Task SetComparisonAsync(string owner,string houseId,bool add)
    {
        db.EnsureWritable();await Owner(owner);MemberSecurity.Id(houseId);
        if(!add){await Users.UpdateOneAsync(x=>x.AppUserId==owner&&x.IsActive,Builders<AppUser>.Update.Pull(x=>x.ComparisonHouseIds,houseId));return;}
        if((await VisibleHouses([houseId])).Count==0)throw new DomainException("NotFound");
        var f=Builders<AppUser>.Filter.Eq(x=>x.AppUserId,owner)&Builders<AppUser>.Filter.Eq(x=>x.IsActive,true)&Builders<AppUser>.Filter.Exists("ComparisonHouseIds.3",false);
        if((await Users.UpdateOneAsync(f,Builders<AppUser>.Update.AddToSet(x=>x.ComparisonHouseIds,houseId))).MatchedCount==0&&!(await Owner(owner)).ComparisonHouseIds.Contains(houseId))throw new DomainException("ComparisonLimit");
    }
    public async Task<List<ResultReviewDto>> ReviewsAsync(string owner)
    {
        await Owner(owner);var rows=mapper.Map<List<ResultReviewDto>>(await Reviews.Find(x=>x.AppUserId==owner).SortByDescending(x=>x.CreatedDate).Limit(200).ToListAsync());
        var houseIds=rows.Select(x=>x.HouseId).Distinct().ToArray();var houses=await db.Collection<House>(db.Settings.HouseCollectionName).Find(Builders<House>.Filter.In(x=>x.HouseId,houseIds)).Project(x=>new{x.HouseId,x.Title}).ToListAsync();var names=houses.ToDictionary(x=>x.HouseId,x=>x.Title);
        foreach(var row in rows)row.HouseTitle=names.GetValueOrDefault(row.HouseId,"—");return rows;
    }
    public async Task<List<ActivityLog>> SecurityEventsAsync(string owner)
    {
        await Owner(owner);return await db.Collection<ActivityLog>(db.Settings.ActivityLogCollectionName).Find(x=>x.ActorId==owner&&x.Action.StartsWith("Security.")).SortByDescending(x=>x.AtUtc).Limit(50).ToListAsync();
    }
    public async Task<ResultReviewDto> ReviewAsync(string owner,string id)
    {
        await Owner(owner);MemberSecurity.Id(id);
        var row=await Reviews.Find(x=>x.ReviewId==id&&x.AppUserId==owner).FirstOrDefaultAsync()??throw new DomainException("NotFound");return mapper.Map<ResultReviewDto>(row);
    }
    public async Task SaveReviewAsync(string owner,string? id,MemberReviewDto dto)
    {
        db.EnsureWritable();MemberSecurity.Validate(dto);var reservation=await TripAsync(owner,dto.ReservationId);
        if(reservation.Status!="Completed")throw new DomainException("ReviewRequiresStay");
        if(id==null){await reviews.CreateReviewAsync(new CreateReviewDto{HouseId=reservation.HouseId,AppUserId=owner,ReservationId=dto.ReservationId,Rating=dto.Rating,Comment=dto.Comment});return;}
        MemberSecurity.Id(id);var b=Builders<Review>.Filter;
        var f=b.Eq(x=>x.ReviewId,id)&b.Eq(x=>x.AppUserId,owner)&b.Eq(x=>x.ReservationId,dto.ReservationId)&(dto.Version==0?b.Eq(x=>x.ReviewVersion,0)|b.Exists("ReviewVersion",false):b.Eq(x=>x.ReviewVersion,dto.Version));
        if((await Reviews.UpdateOneAsync(f,Builders<Review>.Update.Set(x=>x.Comment,dto.Comment).Set(x=>x.Rating,dto.Rating).Set(x=>x.Status,"Pending").Set(x=>x.AdminReply,null).Inc(x=>x.ReviewVersion,1))).MatchedCount==0)throw new DomainException("ConcurrentChange");
    }
    public async Task DeleteReviewAsync(string owner,string id,long version)
    {
        db.EnsureWritable();await Owner(owner);MemberSecurity.Id(id);
        var b=Builders<Review>.Filter;var f=b.Eq(x=>x.ReviewId,id)&b.Eq(x=>x.AppUserId,owner)&(version==0?b.Eq(x=>x.ReviewVersion,0)|b.Exists("ReviewVersion",false):b.Eq(x=>x.ReviewVersion,version));
        if((await Reviews.DeleteOneAsync(f)).DeletedCount==0)throw new DomainException("NotFound");
    }
    public async Task<MemberCancellationDto> CancellationsAsync(string owner)
    {
        await Owner(owner);
        var reservations=mapper.Map<List<ResultReservationDto>>(await Reservations.Find(x=>x.AppUserId==owner).SortByDescending(x=>x.CreatedDate).Limit(500).ToListAsync());await queries.EnrichReservationsAsync(reservations);
        var ids=reservations.Select(x=>x.ReservationId).ToArray();
        return new MemberCancellationDto{Reservations=reservations.ToDictionary(x=>x.ReservationId),
            Requests=await db.Collection<Cancellation>(db.Settings.CancellationCollectionName).Find(Builders<Cancellation>.Filter.In(x=>x.ReservationId,ids)).SortByDescending(x=>x.CreatedDate).ToListAsync(),
            Refunds=await db.Collection<Refund>(db.Settings.RefundCollectionName).Find(Builders<Refund>.Filter.In(x=>x.ReservationId,ids)).ToListAsync()};
    }
}

