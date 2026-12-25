
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MYAcademy_AirbnbProject.Entities
{
    [BsonIgnoreExtraElements]
    public class Review
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string ReviewId { get; set; } = string.Empty;

        public string HouseId { get; set; } = string.Empty;
        public string AppUserId { get; set; } = string.Empty;
        public string ReservationId { get; set; } = string.Empty;
        public string Comment { get; set; } = string.Empty;
        public int Rating { get; set; }
        public DateTime CreatedDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? AdminReply { get; set; }
        public bool IsVerifiedStay { get; set; }
        public long ReviewVersion { get; set; }
    }
}
