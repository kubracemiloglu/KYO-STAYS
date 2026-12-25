using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.HouseDtos;
using Stayholm.Dtos.MemberDtos;
using Stayholm.Dtos.ReservationDtos;
using Stayholm.Dtos.ReviewDtos;
namespace Stayholm.Services.Abstract;
public interface IMemberService
{
    Task<MemberOverviewDto> OverviewAsync(string owner);
    Task<List<ActivityLog>> SecurityEventsAsync(string owner);
    Task<MemberTripsDto> TripsAsync(string owner,string filter,int page=1);
    Task<ResultReservationDto> TripAsync(string owner,string id);
    Task<List<ResultHouseDto>> FavoritesAsync(string owner);
    Task SetFavoriteAsync(string owner,string houseId,bool add);
    Task<List<ResultHouseDto>> ComparisonAsync(string owner);
    Task SetComparisonAsync(string owner,string houseId,bool add);
    Task<List<ResultReviewDto>> ReviewsAsync(string owner);
    Task<ResultReviewDto> ReviewAsync(string owner,string id);
    Task SaveReviewAsync(string owner,string? id,MemberReviewDto dto);
    Task DeleteReviewAsync(string owner,string id,long version);
    Task<MemberCancellationDto> CancellationsAsync(string owner);
}
public interface INotificationService
{
    Task<List<Notification>> ListAsync(string owner,int page=1);
    Task MarkReadAsync(string owner,string id);
    Task PublishAsync(string eventId,string owner,string key,string url,string status="");
    Task PublishCustomAsync(Stayholm.Dtos.EngagementDtos.PublishNotificationDto dto);
}

