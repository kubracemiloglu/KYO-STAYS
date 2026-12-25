using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;


namespace MYAcademy_AirbnbProject.Entities
{
    [BsonIgnoreExtraElements]
    public class AppUser
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string AppUserId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;
        public string Surname { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? Country { get; set; }
        public string? City { get; set; }
        public string?  ProfileImageUrl { get; set; }
        public string? Role { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool IsActive { get; set; }
        public bool IsEmailConfirmed { get; set; }
        public DateTime? LastLoginDate { get; set; }
        public string SecurityStamp { get; set; } = "";
        public bool RequiresEmailConfirmation { get; set; }
        public AccountToken? VerificationToken { get; set; }
        public AccountToken? ResetToken { get; set; }
        public AccountToken? EmailChangeToken { get; set; }
        public string? PendingEmail { get; set; }
        public DateTime? LastTokenRequestUtc { get; set; }
        public int FailedLoginCount { get; set; }
        public DateTime? LockoutEndUtc { get; set; }
        public MemberPreferences Preferences { get; set; } = new();
        public List<string> ComparisonHouseIds { get; set; } = new();
    }
}
