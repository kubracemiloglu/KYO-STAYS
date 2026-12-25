namespace Stayholm.Infrastructure;
public static class BookingRules
{
    public static readonly string[] Statuses = ["Pending", "Confirmed", "Completed", "Cancelled"];
    public static string NormalizeStatus(string? status) => status?.Trim().ToLowerInvariant() switch
    {
        "pending" or "beklemede" => "Pending",
        "confirmed" or "approved" or "onaylandı" or "onaylandi" => "Confirmed",
        "completed" or "tamamlandı" or "tamamlandi" => "Completed",
        "cancelled" or "canceled" or "iptal edildi" or "iptal" => "Cancelled",
        _ => throw new DomainException("InvalidStatus")
    };
    public static bool Overlaps(DateTime start, DateTime end, DateTime otherStart, DateTime otherEnd)
        => start.Date < otherEnd.Date && end.Date > otherStart.Date;
    public static decimal Calculate(DateTime start, DateTime end, int guests, int capacity, decimal price, DateTime today)
    {
        var nights = (end.Date - start.Date).Days;
        if (start.Date < today.Date || nights < 1 || nights > 90) throw new DomainException("InvalidDates");
        if (guests < 1 || guests > capacity) throw new DomainException("InvalidCapacity");
        if (price <= 0 || price != decimal.Truncate(price)) throw new DomainException("InvalidPrice");
        return checked(nights * price);
    }
    public static bool CanTransition(string from, string to) => (NormalizeStatus(from), NormalizeStatus(to)) switch
    {
        ("Pending", "Confirmed" or "Cancelled") => true,
        ("Confirmed", "Completed" or "Cancelled") => true,
        _ => false
    };
    public static DateTime TokyoToday => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo")).Date;
    public static decimal Refund(decimal total, DateTime checkIn, DateTime today) =>
        checkIn.Date.AddDays(-7) >= today.Date ? total : checkIn.Date > today.Date ? decimal.Truncate(total / 2) : 0;
}

