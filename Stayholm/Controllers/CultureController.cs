using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
namespace Stayholm.Controllers;
public class CultureController : Controller
{
    [HttpPost]
    public IActionResult Set(string culture,string? returnUrl)
    {
        if(culture is not ("tr-TR" or "en-US" or "ja-JP"))return BadRequest();
        Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),new CookieOptions{Expires=DateTimeOffset.UtcNow.AddYears(1),HttpOnly=true,IsEssential=true,SameSite=SameSiteMode.Lax,Secure=Request.IsHttps});
        return LocalRedirect(Url.IsLocalUrl(returnUrl)?returnUrl!:"/");
    }
}

