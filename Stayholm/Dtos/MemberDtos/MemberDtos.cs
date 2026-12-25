using System.ComponentModel.DataAnnotations;
using MYAcademy_AirbnbProject.Entities;
namespace Stayholm.Dtos.MemberDtos;
public sealed class RegisterDto
{
    [Required,StringLength(80)] public string Name { get; set; } = "";
    [Required,StringLength(80)] public string Surname { get; set; } = "";
    [Required,EmailAddress,StringLength(254)] public string Email { get; set; } = "";
    [Required,StringLength(128,MinimumLength=12),DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required,Compare(nameof(Password)),DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
public sealed class EmailRequestDto
{
    [Required,EmailAddress,StringLength(254)] public string Email { get; set; } = "";
}
public sealed class TokenDto
{
    [Required,RegularExpression("^[a-fA-F0-9]{24}$")] public string UserId { get; set; } = "";
    [Required,RegularExpression("^[A-Za-z0-9_-]{43}$")] public string Token { get; set; } = "";
}
public sealed class ResetPasswordDto
{
    [Required,RegularExpression("^[a-fA-F0-9]{24}$")] public string UserId { get; set; } = "";
    [Required,RegularExpression("^[A-Za-z0-9_-]{43}$")] public string Token { get; set; } = "";
    [Required,StringLength(128,MinimumLength=12),DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required,Compare(nameof(Password)),DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
public sealed class PasswordChangeDto
{
    [Required,DataType(DataType.Password)] public string CurrentPassword { get; set; } = "";
    [Required,StringLength(128,MinimumLength=12),DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required,Compare(nameof(Password)),DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
public sealed class EmailChangeDto
{
    [Required,EmailAddress,StringLength(254)] public string Email { get; set; } = "";
    [Required,DataType(DataType.Password)] public string CurrentPassword { get; set; } = "";
}
public sealed class ProfileDto
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public string Email { get; set; } = "";
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever] public bool IsEmailConfirmed { get; set; }
    [Required,StringLength(80)] public string Name { get; set; } = "";
    [Required,StringLength(80)] public string Surname { get; set; } = "";
    [StringLength(30),Phone] public string? PhoneNumber { get; set; }
    [StringLength(100)] public string? City { get; set; }
    [StringLength(100)] public string? Country { get; set; }
    [StringLength(2048)] public string? ProfileImageUrl { get; set; }
}
public sealed class PreferencesDto
{
    [Required,RegularExpression("^(tr-TR|en-US|ja-JP)$")] public string Culture { get; set; } = "tr-TR";
    [Required,RegularExpression("^(JPY|USD|TRY)$")] public string DisplayCurrency { get; set; } = "JPY";
    public bool EmailNotifications { get; set; }
    public bool MarketingConsent { get; set; }
}
public sealed class MemberReviewDto
{
    [Required,RegularExpression("^[a-fA-F0-9]{24}$")] public string ReservationId { get; set; } = "";
    [Range(1,5)] public int Rating { get; set; }
    [Required,StringLength(1000,MinimumLength=10)] public string Comment { get; set; } = "";
    public long Version { get; set; }
}
public sealed record EmailEnvelope(string Recipient,string Purpose,string Link,string Culture,DateTime ExpiresUtc,string Body="",string? DeduplicationKey=null);
public sealed record EmailQueueResult(string Status);
public sealed class MemberOverviewDto
{
    public string Name { get; set; } = "";
    public long Upcoming { get; set; }
    public long Trips { get; set; }
    public long Favorites { get; set; }
    public long Unread { get; set; }
}
public sealed class MemberTripsDto
{
    public List<Stayholm.Dtos.ReservationDtos.ResultReservationDto> Trips { get; set; } = [];
    public string Filter { get; set; } = "all";
    public int Page { get; set; } = 1;
    public bool HasNext { get; set; }
}
public sealed class MemberCancellationDto
{
    public List<Cancellation> Requests { get; set; } = [];
    public List<Refund> Refunds { get; set; } = [];
    public Dictionary<string,Stayholm.Dtos.ReservationDtos.ResultReservationDto> Reservations { get; set; } = [];
}

