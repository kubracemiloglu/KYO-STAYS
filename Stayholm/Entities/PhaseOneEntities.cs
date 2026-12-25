using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
namespace MYAcademy_AirbnbProject.Entities;
[BsonIgnoreExtraElements]
public sealed class Cancellation
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)] public string CancellationId { get; set; } = ObjectId.GenerateNewId().ToString();
    public string ReservationId { get; set; } = "";
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "Pending";
    public decimal RefundAmount { get; set; }
    public string RequestedBy { get; set; } = "";
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public List<StatusHistoryEntry> History { get; set; } = [];
}
[BsonIgnoreExtraElements]
public sealed class Refund
{
    [BsonId] public string RefundId { get; set; } = "";
    public string ReservationId { get; set; } = "";
    public string CancellationId { get; set; } = "";
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Simulated";
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
public sealed class StatusHistoryEntry
{
    public string Status { get; set; } = "";
    public DateTime AtUtc { get; set; } = DateTime.UtcNow;
    public string ActorId { get; set; } = "";
}
[BsonIgnoreExtraElements]
public sealed class ReservationHold
{
    [BsonId] public string HoldId { get; set; } = "";
    public string HouseId { get; set; } = "";
    public string AppUserId { get; set; } = "";
    [BsonDateTimeOptions(DateOnly = true)] public DateTime CheckIn { get; set; }
    [BsonDateTimeOptions(DateOnly = true)] public DateTime CheckOut { get; set; }
    public int Guests { get; set; }
    public decimal PricePerNight { get; set; }
    public decimal TotalPrice { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public string? ReservationId { get; set; }
}
[BsonIgnoreExtraElements]
public sealed class BookingCalendar
{
    [BsonId] public string HouseId { get; set; } = "";
    public long Version { get; set; }
    public List<BookingSlot> Entries { get; set; } = [];
}
public sealed class BookingSlot
{
    public ReservationHold Hold { get; set; } = new();
    public Reservation? Reservation { get; set; }
    public bool Projected { get; set; }
}
[BsonIgnoreExtraElements]
public sealed class ActivityLog
{
    [BsonId] public string ActivityLogId { get; set; } = ObjectId.GenerateNewId().ToString();
    public string Action { get; set; } = "";
    public string ActorId { get; set; } = "";
    public DateTime AtUtc { get; set; } = DateTime.UtcNow;
}

