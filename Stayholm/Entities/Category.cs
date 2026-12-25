using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Stayholm.Entities
{
    [BsonIgnoreExtraElements]
    public class Category
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string CategoryId { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;

        public string CategoryIcon { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string? ImageUrl { get; set; }
        public int SortOrder { get; set; }
        public Dictionary<string, string> LocalizedNames { get; set; } = new();
    }
}
