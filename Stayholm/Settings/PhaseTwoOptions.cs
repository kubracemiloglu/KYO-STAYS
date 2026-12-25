namespace Stayholm.Settings;
public sealed class PhaseTwoOptions
{
    public string CollectionPrefix { get; set; } = "";
    public string PublicBaseUrl { get; set; } = "http://localhost:5058";
    public int VerificationMinutes { get; set; } = 1440;
    public int ResetMinutes { get; set; } = 30;
    public int TokenRequestCooldownSeconds { get; set; } = 60;
    public string Collection(string name) => CollectionPrefix + name;
}

