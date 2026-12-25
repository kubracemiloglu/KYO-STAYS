using MYAcademy_AirbnbProject.Entities;
namespace Stayholm.Services.Abstract;
public interface ICancellationService
{
    Task<List<Cancellation>> ListAsync();
    Task RequestAsync(string reservationId,string reason,string actorId,bool admin);
    Task DecideAsync(string id,bool approve,string actorId);
    Task<List<Refund>> RefundsAsync();
    Task UpdateRefundAsync(string id,bool simulate);
}

