namespace Stayholm.Dtos.ReservationDtos
{
    public class ResultReservationDto
    {
        public string? ExistingReviewId { get; set; }
        public string ReservationId { get; set; } = string.Empty;
        public string HouseId { get; set; } = string.Empty;
        public string AppUserId { get; set; } = string.Empty;
        public DateTime CheckInDate { get; set; }
        public DateTime CheckOutDate { get; set; }
        public int GuestCount { get; set; }
        public decimal TotalPrice { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public decimal PricePerNight { get; set; }
        public string Currency { get; set; } = "JPY";
        public string ReservationCode { get; set; } = "";
        public string UserName { get; set; } = "";
        public string HouseTitle { get; set; } = "";
        public List<MYAcademy_AirbnbProject.Entities.StatusHistoryEntry> StatusHistory { get; set; } = new();
    }
}
