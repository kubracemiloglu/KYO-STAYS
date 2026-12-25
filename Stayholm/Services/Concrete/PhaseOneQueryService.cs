using AutoMapper;
using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.CategoryDtos;
using Stayholm.Dtos.HouseDtos;
using Stayholm.Dtos.ReservationDtos;
using Stayholm.Dtos.ReviewDtos;
using Stayholm.Entities;
using Stayholm.Infrastructure;
using Stayholm.Models;
using Stayholm.Services.Abstract;
using Stayholm.Settings;
using Microsoft.Extensions.Options;
namespace Stayholm.Services.Concrete;
public sealed class PhaseOneQueryService(MongoContext db, IMapper mapper, IOptions<ReservationOptions> options) : IPhaseOneQueryService
{
    private async Task<Dictionary<string,string>> UserNames(IEnumerable<string> ids)
    {
        var keys = ids.Distinct().Where(x => ObjectId.TryParse(x,out _)).ToArray();
        var rows = await db.Collection<AppUser>(db.Settings.AppUserCollectionName).Find(Builders<AppUser>.Filter.In(x => x.AppUserId, keys)).Project(x => new {x.AppUserId,x.Name,x.Surname}).ToListAsync();
        return rows.ToDictionary(x => x.AppUserId, x => x.Name + " " + x.Surname);
    }
    private async Task<Dictionary<string,string>> HouseNames(IEnumerable<string> ids)
    {
        var keys = ids.Distinct().Where(x => ObjectId.TryParse(x,out _)).ToArray();
        var rows = await db.Collection<House>(db.Settings.HouseCollectionName).Find(Builders<House>.Filter.In(x => x.HouseId, keys)).Project(x => new {x.HouseId,x.Title,x.LocalizedTitles}).ToListAsync();
        return rows.ToDictionary(x => x.HouseId,x => LocalizedText.Get(x.Title,x.LocalizedTitles));
    }
    public async Task EnrichReservationsAsync(List<ResultReservationDto> rows)
    {
        var users = await UserNames(rows.Select(x=>x.AppUserId));
        var houses = await HouseNames(rows.Select(x=>x.HouseId));
        foreach(var row in rows) { row.UserName=users.GetValueOrDefault(row.AppUserId,"—"); row.HouseTitle=houses.GetValueOrDefault(row.HouseId,"—"); }
    }
    public async Task<List<ResultReviewDto>> ReviewsAsync(string? houseId = null, bool approvedOnly = false)
    {
        var f=Builders<Review>.Filter.Empty;
        if(houseId!=null) f &= Builders<Review>.Filter.Eq(x=>x.HouseId,houseId);
        if(approvedOnly) f &= Builders<Review>.Filter.In(x=>x.Status,new[]{"Approved","published"});
        var entities=await db.Collection<Review>(db.Settings.ReviewCollectionName).Find(f).SortByDescending(x=>x.CreatedDate).Limit(1000).ToListAsync();
        var rows=mapper.Map<List<ResultReviewDto>>(entities);
        var users=await UserNames(rows.Select(x=>x.AppUserId)); var houses=await HouseNames(rows.Select(x=>x.HouseId));
        foreach(var row in rows){row.UserName=users.GetValueOrDefault(row.AppUserId,"—"); row.HouseTitle=houses.GetValueOrDefault(row.HouseId,"—");}
        return rows;
    }
    public async Task<HouseListModel> SearchAsync(HouseSearchModel search)
    {
        var b=Builders<House>.Filter;
        var f=b.Eq(x=>x.IsActive,true) & (b.Eq(x=>x.PublicationStatus,"Published")|b.Exists("PublicationStatus",false));
        if(!string.IsNullOrWhiteSpace(search.Query)) f &= b.Regex(x=>x.Title,new BsonRegularExpression(System.Text.RegularExpressions.Regex.Escape(search.Query.Trim()),"i"));
        if(!string.IsNullOrEmpty(search.CategoryId) && ObjectId.TryParse(search.CategoryId,out _)) f &= b.Eq(x=>x.CategoryId,search.CategoryId);
        if(search.MinPrice.HasValue) f &= b.Gte(x=>x.PricePerNight,search.MinPrice.Value);
        if(search.MaxPrice.HasValue) f &= b.Lte(x=>x.PricePerNight,search.MaxPrice.Value);
        if(search.Guests.HasValue) f &= b.Gte(x=>x.GuestCapacity,search.Guests.Value);
        if(!string.IsNullOrWhiteSpace(search.District)) f &= b.Eq(x=>x.District,search.District);
        if(search.CheckIn.HasValue && search.CheckOut.HasValue)
        {
            var calendars=await db.Collection<BookingCalendar>(options.Value.CalendarCollectionName).Find(x=>x.Entries.Any(e=>
                (e.Reservation!=null && e.Reservation.Status!="Cancelled" || e.Reservation==null && e.Hold.ExpiresAtUtc>DateTime.UtcNow) &&
                e.Hold.CheckIn<search.CheckOut.Value.Date && e.Hold.CheckOut>search.CheckIn.Value.Date)).Project(x=>x.HouseId).ToListAsync();
            f &= b.Nin(x=>x.HouseId,calendars);
        }
        var categories=await db.Collection<Category>(db.Settings.CategoryCollectionName).Find(x=>x.IsActive).SortBy(x=>x.SortOrder).ToListAsync();
        f &= b.In(x=>x.CategoryId,categories.Select(x=>x.CategoryId));
        var collection=db.Collection<House>(db.Settings.HouseCollectionName);
        var total=await collection.CountDocumentsAsync(f);
        var rows=await collection.Find(f).SortByDescending(x=>x.IsFeatured).ThenBy(x=>x.Title).Skip((search.Page-1)*12).Limit(12).ToListAsync();
        return new HouseListModel{Search=search,Houses=mapper.Map<List<ResultHouseDto>>(rows),Categories=mapper.Map<List<ResultCategoryDto>>(categories),Total=total};
    }
    public async Task<HouseDetailModel?> DetailAsync(string id)
    {
        if(!ObjectId.TryParse(id,out _))return null;
        var house=await db.Collection<House>(db.Settings.HouseCollectionName).Find(x=>x.HouseId==id && x.IsActive && x.PublicationStatus=="Published").FirstOrDefaultAsync();
        if(house==null)return null;
        var category=await db.Collection<Category>(db.Settings.CategoryCollectionName).Find(x=>x.CategoryId==house.CategoryId && x.IsActive).FirstOrDefaultAsync();
        if(category==null)return null;
        return new HouseDetailModel{House=mapper.Map<GetByIdHouseDto>(house),CategoryName=LocalizedText.Get(category.CategoryName,category.LocalizedNames),Reviews=await ReviewsAsync(id,true)};
    }
    public async Task<DashboardModel> DashboardAsync(DateTime from,DateTime to)
    {
        var tokyo=TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");
        var utcFrom=TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(from,DateTimeKind.Unspecified),tokyo);
        var utcTo=TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(to,DateTimeKind.Unspecified),tokyo);
        var rs=db.Collection<Reservation>(db.Settings.ReservationCollectionName);
        var reservations=await rs.Find(x=>x.CreatedDate>=utcFrom && x.CreatedDate<utcTo).ToListAsync();
        var houses=await db.Collection<House>(db.Settings.HouseCollectionName).Find(FilterDefinition<House>.Empty).Project(x=>new{x.HouseId,x.Title,x.District,x.IsActive}).ToListAsync();
        var reviewScores=await db.Collection<Review>(db.Settings.ReviewCollectionName).Find(x=>x.Status=="Approved"||x.Status=="published").Project(x=>x.Rating).ToListAsync();
        var occupied=await rs.Find(x=>x.Status!="Cancelled" && x.CheckInDate<to && x.CheckOutDate>from).Project(x=>new{x.HouseId,x.CheckInDate,x.CheckOutDate}).ToListAsync();
        var activeIds=houses.Where(x=>x.IsActive).Select(x=>x.HouseId).ToHashSet();
        var houseById=houses.ToDictionary(x=>x.HouseId);
        var nights=occupied.Where(x=>activeIds.Contains(x.HouseId)).Sum(x=>Math.Max(0,(Math.Min(to.Ticks,x.CheckOutDate.Ticks)-Math.Max(from.Ticks,x.CheckInDate.Ticks))/(double)TimeSpan.TicksPerDay));
        var recent=mapper.Map<List<ResultReservationDto>>(reservations.OrderByDescending(x=>x.CreatedDate).Take(10).ToList()); await EnrichReservationsAsync(recent);
        return new DashboardModel {
            From=from,To=to,Houses=houses.Count,Users=await db.Collection<AppUser>(db.Settings.AppUserCollectionName).CountDocumentsAsync(FilterDefinition<AppUser>.Empty),
            Reservations=reservations.Count,Pending=reservations.Count(x=>x.Status=="Pending"),ReservationAmount=reservations.Where(x=>x.Status!="Cancelled").Sum(x=>x.TotalPrice),
            AverageRating=reviewScores.Count==0?0:reviewScores.Average(),Occupancy=activeIds.Count==0?0:Math.Round(nights/(activeIds.Count*(to-from).TotalDays)*100,1),
            Monthly=reservations.GroupBy(x=>TimeZoneInfo.ConvertTimeFromUtc(x.CreatedDate,tokyo).ToString("yyyy-MM")).OrderBy(x=>x.Key).Select(x=>new MonthlyMetric(x.Key,x.Count(),x.Where(r=>r.Status!="Cancelled").Sum(r=>r.TotalPrice))).ToList(),
            StatusCounts=reservations.GroupBy(x=>x.Status).ToDictionary(x=>x.Key,x=>x.Count()),Recent=recent,
            PopularHouses=reservations.GroupBy(x=>x.HouseId).OrderByDescending(x=>x.Count()).Take(5).Select(x=>new NamedMetric(houseById.GetValueOrDefault(x.Key)?.Title??"—",x.Count())).ToList(),
            PopularDistricts=reservations.GroupBy(x=>houseById.GetValueOrDefault(x.HouseId)?.District??"—").OrderByDescending(x=>x.Count()).Take(5).Select(x=>new NamedMetric(x.Key,x.Count())).ToList(),
            Activities=await db.Collection<ActivityLog>(db.Settings.ActivityLogCollectionName).Find(x=>x.AtUtc>=utcFrom && x.AtUtc<utcTo).SortByDescending(x=>x.AtUtc).Limit(10).ToListAsync()
        };
    }
}

