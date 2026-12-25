using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stayholm.Dtos.EngagementDtos;
using Stayholm.Services.Abstract;
namespace Stayholm.Controllers;
[Authorize(Roles="Admin")]
public class EngagementController(IEngagementService service,INotificationService notifications) : Controller
{
    public async Task<IActionResult> Index(string module,int page=1,string? query=null){ViewBag.Query=query;return View(await service.AdminListAsync(module,page,query));}
    [HttpPost]public async Task<IActionResult> Reply(ContactReplyDto model)
    {
        if(!ModelState.IsValid)return BadRequest();await service.ReplyAsync(model);return RedirectToAction(nameof(Index),new{module="contact"});
    }
    [HttpPost]public async Task<IActionResult> ContactStatus(string id,string status,long version){await service.SetContactStatusAsync(id,status,version);return RedirectToAction(nameof(Index),new{module="contact"});}
    [HttpPost]public async Task<IActionResult> Unsubscribe(string id){await service.AdminUnsubscribeAsync(id);return RedirectToAction(nameof(Index),new{module="newsletter"});}
    [HttpPost]public async Task<IActionResult> Notify(PublishNotificationDto model){if(!ModelState.IsValid)return BadRequest();await notifications.PublishCustomAsync(model);return RedirectToAction(nameof(Index),new{module="notifications"});}
}

