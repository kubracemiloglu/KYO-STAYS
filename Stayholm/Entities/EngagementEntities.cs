using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
namespace Stayholm.Entities;
[BsonIgnoreExtraElements]
public sealed class ContactMessage
{
    [BsonId,BsonRepresentation(BsonType.ObjectId)] public string Id { get; set; } = "";
    public string? AppUserId { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Message { get; set; } = "";
    public string Status { get; set; } = "Unread";
    public string? Reply { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public long Version { get; set; }
}
[BsonIgnoreExtraElements]
public sealed class NewsletterSubscriber
{
    [BsonId] public string Id { get; set; } = "";
    public string Email { get; set; } = "";
    public string Culture { get; set; } = "tr-TR";
    public string Status { get; set; } = "Pending";
    public string? ConfirmHash { get; set; }
    public string? UnsubscribeHash { get; set; }
    public DateTime ExpiresUtc { get; set; }
    public DateTime? UnsubscribeExpiresUtc { get; set; }
    public DateTime LastRequestUtc { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

