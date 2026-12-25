using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using Stayholm.Models;
using Stayholm.Services.Abstract;
using System.Security.Claims;
namespace Stayholm.Controllers;
public partial class AccountController(IAccountService accounts,IStringLocalizer<SharedResource> text) : Controller
{
    [AllowAnonymous,HttpGet] public IActionResult Login(string? returnUrl=null){ViewBag.ReturnUrl=returnUrl;return View(new LoginModel());}
    [AllowAnonymous,HttpPost,EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginModel model,string? returnUrl=null)
    {
        ViewBag.ReturnUrl=returnUrl;
        if(!ModelState.IsValid)return View(model);
        var user=await accounts.AuthenticateAsync(model.Email,model.Password);
        if(user==null){ModelState.AddModelError("",text["InvalidLogin"]);return View(model);}
        var claims=new[]{new Claim(ClaimTypes.NameIdentifier,user.AppUserId),new Claim(ClaimTypes.Name,user.Name+" "+user.Surname),new Claim(ClaimTypes.Role,user.Role=="Admin"?"Admin":"Customer"),new Claim("security_stamp",user.SecurityStamp)};
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,new ClaimsPrincipal(new ClaimsIdentity(claims,CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties{IsPersistent=model.RememberMe,ExpiresUtc=DateTimeOffset.UtcNow.AddHours(model.RememberMe?168:8)});
        return Url.IsLocalUrl(returnUrl)?LocalRedirect(returnUrl!):RedirectToAction(user.Role=="Admin"?"Index":"Index",user.Role=="Admin"?"Dashboard":"Explore");
    }
    [Authorize,HttpPost] public async Task<IActionResult> Logout(){await HttpContext.SignOutAsync();return RedirectToAction("Index","Home");}
    [AllowAnonymous] public IActionResult AccessDenied()=>View();
}

