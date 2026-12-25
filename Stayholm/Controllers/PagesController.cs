using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Stayholm.Dtos.EngagementDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using System.Globalization;
using System.Security.Claims;
namespace Stayholm.Controllers;
public class PagesController(ICatalogService catalog,IEngagementService engagement) : Controller
{
    public async Task<IActionResult> Index(string module="guides",int page=1,string? query=null)
    {
        if(module is not ("districts" or "attractions" or "guides" or "faq" or "content"))return NotFound();
        return View(await catalog.ListAsync(module,page,true,query));
    }
    public async Task<IActionResult> Details(string module,string id)
    {
        if(module is not ("districts" or "attractions" or "guides" or "faq" or "content"))return NotFound();
        var dto=await catalog.FindAsync(module,id,true);return dto==null?NotFound():View(dto);
    }
    [HttpGet]public async Task<IActionResult> Contact(){ViewBag.Settings=(await catalog.ListAsync("settings",1,true)).Items.Where(x=>x.Key is "ContactEmail" or "SupportPhone").ToList();return View(new ContactDto());}
    [HttpPost,EnableRateLimiting("publicforms")]public async Task<IActionResult> Contact(ContactDto model)
    {
        if(!ModelState.IsValid){ViewBag.Settings=(await catalog.ListAsync("settings",1,true)).Items.Where(x=>x.Key is "ContactEmail" or "SupportPhone").ToList();return View(model);}
        await engagement.SubmitContactAsync(model,User.FindFirstValue(ClaimTypes.NameIdentifier));return View("Notice","ContactRecorded");
    }
    [HttpGet]public IActionResult Newsletter()=>View(new NewsletterDto());
    [HttpPost,EnableRateLimiting("publicforms")]public async Task<IActionResult> Newsletter(NewsletterDto model)
    {
        if(!ModelState.IsValid)return View(model);await engagement.SubscribeAsync(model,CultureInfo.CurrentUICulture.Name);return View("Notice","NewsletterRequestRecorded");
    }
    private void PrivateToken(){Response.Headers["Referrer-Policy"]="no-referrer";Response.Headers.CacheControl="no-store";Response.Headers["X-Robots-Tag"]="noindex, nofollow";}
    [HttpGet]public IActionResult ConfirmNewsletter(string id,string token){PrivateToken();return View("NewsletterToken",new NewsletterTokenDto{Id=id,Token=token});}
    [HttpPost,EnableRateLimiting("publicforms")]public async Task<IActionResult> ConfirmNewsletter(NewsletterTokenDto model)
    {
        PrivateToken();if(!ModelState.IsValid)return View("NewsletterToken",model);await engagement.ConfirmNewsletterAsync(model);return View("Notice","NewsletterConfirmed");
    }
    [HttpGet]public IActionResult Unsubscribe(string id,string token){PrivateToken();return View("NewsletterToken",new NewsletterTokenDto{Id=id,Token=token});}
    [HttpPost,EnableRateLimiting("publicforms")]public async Task<IActionResult> Unsubscribe(NewsletterTokenDto model)
    {
        PrivateToken();if(!ModelState.IsValid)return View("NewsletterToken",model);await engagement.UnsubscribeAsync(model);return View("Notice","NewsletterUnsubscribed");
    }
    [HttpGet]public IActionResult RequestUnsubscribe()=>View(new Stayholm.Dtos.MemberDtos.EmailRequestDto());
    [HttpPost,EnableRateLimiting("publicforms")]public async Task<IActionResult> RequestUnsubscribe(Stayholm.Dtos.MemberDtos.EmailRequestDto model)
    {
        if(!ModelState.IsValid)return View(model);await engagement.RequestUnsubscribeAsync(model.Email);return View("Notice","EmailRequestRecorded");
    }
}

