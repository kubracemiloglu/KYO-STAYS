using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.ReservationDtos;
namespace Stayholm.Services.Abstract;
public interface IBookingService
{
    Task<ReservationHold> HoldAsync(CreateReservationDto request, string actorId);
    Task<Reservation> CommitAsync(string houseId, string holdId, string actorId);
    Task ChangeStatusAsync(string reservationId, string status, string actorId);
    Task<Reservation?> FindAsync(string id);
    Task<bool> IsAvailableAsync(string houseId, DateTime checkIn, DateTime checkOut);
    Task ReconcileAsync(CancellationToken cancellationToken = default);
}

