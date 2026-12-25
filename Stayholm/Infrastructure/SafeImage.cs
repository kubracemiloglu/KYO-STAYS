namespace Stayholm.Infrastructure;
public static class SafeImage
{
    public static bool IsAllowed(string? url) => string.IsNullOrWhiteSpace(url) || (url.StartsWith('/') && !url.StartsWith("//") && !url.Contains('\\')) || (Uri.TryCreate(url,UriKind.Absolute,out var uri) && uri.Scheme=="https");
    public static string Display(string? url) => !string.IsNullOrWhiteSpace(url) && IsAllowed(url) ? url : "/images/house-placeholder.svg";
}
