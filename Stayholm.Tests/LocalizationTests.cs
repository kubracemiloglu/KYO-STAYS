using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Stayholm;
using Xunit;
namespace Stayholm.Tests;
public class LocalizationTests
{
    [Theory][InlineData("tr-TR","Giriş yap")][InlineData("en-US","Sign in")][InlineData("ja-JP","ログイン")]
    public void ResourceAssembliesContainTranslations(string culture,string expected)
    {
        var manager=new ResourceManager("Stayholm.Resources.SharedResource",typeof(SharedResource).Assembly);
        Assert.Equal(expected,manager.GetString("Login",new CultureInfo(culture)));
    }
    [Fact]public void LiteralViewKeysExistInAllThreeLanguages()
    {
        var root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../Stayholm"));
        var keys=Directory.EnumerateFiles(Path.Combine(root,"Views"),"*.cshtml",SearchOption.AllDirectories).SelectMany(file=>Regex.Matches(File.ReadAllText(file),"T\\[\\\"([^\\\"]+)\\\"\\]").Select(m=>m.Groups[1].Value)).Distinct();
        foreach(var culture in new[]{"tr-TR","en-US","ja-JP"})
        {
            var resource=XDocument.Load(Path.Combine(root,"Resources","SharedResource."+culture+".resx"));var names=resource.Root!.Elements("data").Select(x=>x.Attribute("name")!.Value).ToHashSet();
            foreach(var key in keys)Assert.Contains(key,names);
        }
    }
}
