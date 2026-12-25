using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
namespace MYAcademy_AirbnbProject.Entities
{
    [BsonIgnoreExtraElements]
    public class House
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string HouseId { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string District { get; set; } = string.Empty;
        public string CategoryId { get; set; } = string.Empty;
        public decimal PricePerNight { get; set; }
        public int GuestCapacity { get; set; }
        public int BedroomCount { get; set; }
        public int BathroomCount { get; set; }
        public double Rating { get; set; }
        public int ReviewCount { get; set; }
        public List<string> Amenities { get; set; } = [];
        public List<string> ImageUrls { get; set; } = [];
        public bool IsFeatured { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
        public string PublicationStatus { get; set; } = "Published";
        public string? DistrictId { get; set; }
        public List<string> AmenityIds { get; set; } = new();
        public Dictionary<string, string> LocalizedTitles { get; set; } = new();
        public Dictionary<string, string> LocalizedDescriptions { get; set; } = new();
    }
}
