using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
namespace MYAcademy_AirbnbProject.Entities;
public sealed class AccountToken
{
    public string Hash { get; set; } = "";
    public string Stamp { get; set; } = "";
    public DateTime ExpiresUtc { get; set; }
}
public sealed class MemberPreferences
{
    public string Culture { get; set; } = "tr-TR";
    public string DisplayCurrency { get; set; } = "JPY";
    public bool EmailNotifications { get; set; }
    public bool MarketingConsent { get; set; }
}
[BsonIgnoreExtraElements]
public sealed class Favorite
{
    [BsonId] public string FavoriteId { get; set; } = "";
    public string AppUserId { get; set; } = "";
    public string HouseId { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
[BsonIgnoreExtraElements]
public sealed class Notification
{
    [BsonId] public string NotificationId { get; set; } = "";
    public string AppUserId { get; set; } = "";
    public string MessageKey { get; set; } = "";
    public string StatusKey { get; set; } = "";
    public string? Message { get; set; }
    public Dictionary<string,string> Messages { get; set; } = [];
    public string LocalUrl { get; set; } = "/Member";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReadUtc { get; set; }
}
[BsonIgnoreExtraElements]
public sealed class EmailOutbox
{
    [BsonId] public string EmailOutboxId { get; set; } = "";
    public string Purpose { get; set; } = "";
    public string ProtectedPayload { get; set; } = "";
    public string Status { get; set; } = "AwaitingTransport";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresUtc { get; set; }
}

