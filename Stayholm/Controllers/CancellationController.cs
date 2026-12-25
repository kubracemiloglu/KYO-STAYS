using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using System.Security.Claims;
namespace Stayholm.Controllers;
[Authorize(Roles="Admin"),ValidObjectId]
public class CancellationController(ICancellationService cancellations,IReservationService reservations) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Reservations=await reservations.GetAllReservationsAsync();ViewBag.Refunds=await cancellations.RefundsAsync();return View(await cancellations.ListAsync());
    }
    [HttpPost, ActionName("Request")]public async Task<IActionResult> RequestCancellation(string id,string reason)
    {
        await cancellations.RequestAsync(id,reason,User.FindFirstValue(ClaimTypes.NameIdentifier)!,true);return RedirectToAction(nameof(Index));
    }
    [HttpPost]public async Task<IActionResult> Decide(string id,bool approve)
    {
        await cancellations.DecideAsync(id,approve,User.FindFirstValue(ClaimTypes.NameIdentifier)!);return RedirectToAction(nameof(Index));
    }
    [HttpPost]public async Task<IActionResult> UpdateRefund(string id,bool simulate){await cancellations.UpdateRefundAsync(id,simulate);return RedirectToAction(nameof(Index));}
}

