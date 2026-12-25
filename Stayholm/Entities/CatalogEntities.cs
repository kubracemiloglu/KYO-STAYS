using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
namespace Stayholm.Entities;
[BsonIgnoreExtraElements(Inherited=true)]
public class CatalogDocument
{
    [BsonId,BsonRepresentation(BsonType.ObjectId)] public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public Dictionary<string,string> Titles { get; set; } = [];
    public Dictionary<string,string> Bodies { get; set; } = [];
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public string? ImageUrl { get; set; }
    public string Kind { get; set; } = "";
    public string? DistrictId { get; set; }
    public string? ParentDistrictId { get; set; }
    public List<string> WardIds { get; set; } = [];
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? Key { get; set; }
    public string? Value { get; set; }
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
    public long Version { get; set; }
}
public sealed class District : CatalogDocument { }
public sealed class Amenity : CatalogDocument { }
public sealed class Attraction : CatalogDocument { }
public sealed class TravelGuide : CatalogDocument { }
public sealed class FAQ : CatalogDocument { }
public sealed class SiteSetting : CatalogDocument { }
public sealed class SiteContent : CatalogDocument { }

