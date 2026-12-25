namespace Stayholm.Settings;
public sealed class ReservationOptions
{
    public int HoldMinutes { get; set; } = 15;
    public string CalendarCollectionName { get; set; } = "BookingCalendars";
}

