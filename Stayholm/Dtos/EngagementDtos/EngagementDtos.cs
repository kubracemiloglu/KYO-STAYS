using System.ComponentModel.DataAnnotations;
using Stayholm.Entities;
using MYAcademy_AirbnbProject.Entities;
namespace Stayholm.Dtos.EngagementDtos;
public sealed class ContactDto
{
    [Required,StringLength(100)] public string Name { get; set; } = "";
    [Required,EmailAddress,StringLength(254)] public string Email { get; set; } = "";
    [Required,StringLength(180)] public string Subject { get; set; } = "";
    [Required,StringLength(3000,MinimumLength=10)] public string Message { get; set; } = "";
}
public sealed class ContactReplyDto
{
    [Required,RegularExpression("^[a-fA-F0-9]{24}$")] public string Id { get; set; } = "";
    [Required,StringLength(3000)] public string Reply { get; set; } = "";
    public long Version { get; set; }
}
public sealed class NewsletterDto
{
    [Required,EmailAddress,StringLength(254)] public string Email { get; set; } = "";
    [Range(typeof(bool),"true","true",ErrorMessage="ConsentRequired")] public bool Consent { get; set; }
}
public sealed class NewsletterTokenDto
{
    [Required,RegularExpression("^[A-Fa-f0-9]{64}$")] public string Id { get; set; } = "";
    [Required,RegularExpression("^[A-Za-z0-9_-]{43}$")] public string Token { get; set; } = "";
}
public sealed record OutboxMetadataDto(string Id,string Purpose,string Status,DateTime CreatedUtc,DateTime ExpiresUtc);
public sealed class EngagementAdminDto
{
    public string Module { get; set; } = "";
    public List<ContactMessage> Contacts { get; set; } = [];
    public List<NewsletterSubscriberDto> Subscribers { get; set; } = [];
    public List<ActivityLog> Activities { get; set; } = [];
    public Dictionary<string,string> Actors { get; set; } = [];
    public List<OutboxMetadataDto> Outbox { get; set; } = [];
    public List<Notification> Notifications { get; set; } = [];
    public List<RecipientDto> Recipients { get; set; } = [];
    public int Page { get; set; } = 1;
    public bool HasNext { get; set; }
}
public sealed record NewsletterSubscriberDto(string Id,string Email,string Status,DateTime CreatedUtc);
public sealed record RecipientDto(string Id,string Name);
public sealed class PublishNotificationDto
{
    [Required,RegularExpression("^[a-fA-F0-9]{24}$")] public string AppUserId { get; set; } = "";
    [Required,RegularExpression("^[a-fA-F0-9]{32}$")] public string OperationId { get; set; } = "";
    [Required,StringLength(1000)] public string Message { get; set; } = "";
    public Dictionary<string,string> Messages { get; set; } = [];
}

