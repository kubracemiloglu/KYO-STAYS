
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MYAcademy_AirbnbProject.Entities
{
    [BsonIgnoreExtraElements]
    public class Reservation
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string ReservationId { get; set; } = string.Empty;
        public string HouseId { get; set; } = string.Empty;
        public string AppUserId { get; set; } = string.Empty;
        [BsonDateTimeOptions(DateOnly = true)]
        public DateTime CheckInDate { get; set; }
        [BsonDateTimeOptions(DateOnly = true)]
        public DateTime CheckOutDate { get; set; }
        public int GuestCount { get; set; }
        public decimal TotalPrice { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public decimal PricePerNight { get; set; }
        public long ProjectionRevision { get; set; }
        public string Currency { get; set; } = "JPY";
        public string ReservationCode { get; set; } = "";
        public List<StatusHistoryEntry> StatusHistory { get; set; } = new();
    }
}
