namespace Stayholm.Infrastructure;
public static class StayPhoto
{
    // Keep original URLs in MongoDB. Street scenes follow room photos.
    public static IEnumerable<string> Order(IEnumerable<string>? images)=>
        (images??[]).Where(x=>!string.IsNullOrWhiteSpace(x)).OrderBy(x=>x.Contains("1783613771378")||x.Contains("1764057145915")?1:0);
    public static string Url(string? source,int width=560)
    {
        var url=SafeImage.Display(source);
        if(url.Contains("1621139151681"))return "/brand/3.webp";
        return url.StartsWith("/kyoto/photo-")&&url.EndsWith(".jpg")&&File.Exists(Path.Combine(Directory.GetCurrentDirectory(),"wwwroot",url.TrimStart('/')+"."+width+".webp"))?url+"."+width+".webp":url;
    }
}
