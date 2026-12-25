namespace Stayholm.Services.Abstract;
public sealed class PortalSettingsDto
{
    public string SiteTitle { get; set; } = "KYO STAYS";
    public string? DefaultCheckIn { get; set; }
    public string? DefaultCheckOut { get; set; }
    public string? NewsletterNotice { get; set; }
    public string? ReservationNotice { get; set; }
}
public interface IPortalSettingsService { Task<PortalSettingsDto> GetAsync(); }
