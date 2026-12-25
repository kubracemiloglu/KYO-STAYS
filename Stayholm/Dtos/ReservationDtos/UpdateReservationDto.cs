using System.ComponentModel.DataAnnotations;
namespace Stayholm.Dtos.ReservationDtos
{
    public class UpdateReservationDto
    {
        [Required, RegularExpression("^[a-fA-F0-9]{24}$")]
        public string ReservationId { get; set; } = string.Empty;
        [Required, RegularExpression("^[a-fA-F0-9]{24}$")]
        public string HouseId { get; set; } = string.Empty;
        [Required, RegularExpression("^[a-fA-F0-9]{24}$")]
        public string AppUserId { get; set; } = string.Empty;
        public DateTime CheckInDate { get; set; }
        public DateTime CheckOutDate { get; set; }
        [Range(1, 50)]
        public int GuestCount { get; set; }
        public decimal TotalPrice { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime CreatedDate { get; set; }
    }
}
