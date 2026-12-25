using Stayholm.Models;
using Stayholm.Dtos.ReservationDtos;
using Stayholm.Dtos.ReviewDtos;
namespace Stayholm.Services.Abstract;
public interface IPhaseOneQueryService
{
    Task EnrichReservationsAsync(List<ResultReservationDto> reservations);
    Task<List<ResultReviewDto>> ReviewsAsync(string? houseId = null, bool approvedOnly = false);
    Task<HouseListModel> SearchAsync(HouseSearchModel search);
    Task<HouseDetailModel?> DetailAsync(string id);
    Task<DashboardModel> DashboardAsync(DateTime from, DateTime to);
}

