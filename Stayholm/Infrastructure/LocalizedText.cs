using System.Globalization;
namespace Stayholm.Infrastructure;
public static class LocalizedText
{
    public static string Get(string fallback, Dictionary<string, string>? translations)
    {
        var code = CultureInfo.CurrentUICulture.Name;
        return translations != null && translations.TryGetValue(code, out var text) && !string.IsNullOrWhiteSpace(text) ? text : fallback;
    }
    public static string Yen(decimal value) => value.ToString("N0", CultureInfo.CurrentCulture) + " ¥";
}

