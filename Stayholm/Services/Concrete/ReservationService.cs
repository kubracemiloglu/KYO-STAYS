using AutoMapper;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.ReservationDtos;
using Stayholm.Services.Abstract;
using Stayholm.Settings;
using Stayholm.Infrastructure;
using System.Security.Claims;
namespace Stayholm.Services.Concrete;
public class ReservationService : IReservationService
{
    private readonly IMongoCollection<Reservation> _reservationCollection;
    private readonly IMapper _mapper;
    private readonly IBookingService _booking;
    private readonly IPhaseOneQueryService _queries;
    private readonly IHttpContextAccessor _http;
    public ReservationService(IMapper mapper,IOptions<DatabaseSettings> mongoDbSetting,MongoContext db,IBookingService booking,IPhaseOneQueryService queries,IHttpContextAccessor http)
    {
        _reservationCollection=db.Collection<Reservation>(mongoDbSetting.Value.ReservationCollectionName);_mapper=mapper;_booking=booking;_queries=queries;_http=http;
    }
    public async Task CreateReservationAsync(CreateReservationDto dto)
    {
        var hold=await _booking.HoldAsync(dto,dto.AppUserId);
        await _booking.CommitAsync(dto.HouseId,hold.HoldId,dto.AppUserId);
    }
    // Cancellation preserves history; reservations are not physically deleted.
    public Task DeleteReservationAsync(string id)=>_booking.ChangeStatusAsync(id,"Cancelled",Actor);
    public async Task<List<ResultReservationDto>> GetAllReservationsAsync()
    {
        var values=await _reservationCollection.Find(x=>true).SortByDescending(x=>x.CreatedDate).ToListAsync();
        var result=_mapper.Map<List<ResultReservationDto>>(values); await _queries.EnrichReservationsAsync(result);return result;
    }
    public async Task<GetReservationByIdDto> GetByIdReservationAsync(string id)
    {
        var entity=await _reservationCollection.Find(x=>x.ReservationId==id).FirstOrDefaultAsync();
        var result=_mapper.Map<GetReservationByIdDto>(entity);if(result==null)return null!;
        var row=_mapper.Map<ResultReservationDto>(entity);await _queries.EnrichReservationsAsync([row]);result.UserName=row.UserName;result.HouseTitle=row.HouseTitle;return result;
    }
    public Task UpdateReservationAsync(UpdateReservationDto dto)=>_booking.ChangeStatusAsync(dto.ReservationId,dto.Status,Actor);
    private string Actor=>_http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)??"system";
}

