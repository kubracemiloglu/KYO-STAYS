using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stayholm.Dtos.ReservationDtos;
using Stayholm.Infrastructure;
using Stayholm.Models;
using Stayholm.Services.Abstract;
using System.Security.Claims;
namespace Stayholm.Controllers;
[ValidObjectId]
public class ExploreController(IPhaseOneQueryService queries,IBookingService booking) : Controller
{
    public async Task<IActionResult> Index(HouseSearchModel search)
    {
        if(!ModelState.IsValid)return View(new HouseListModel{Search=search});
        return View(await queries.SearchAsync(search));
    }
    public async Task<IActionResult> Details(string id){var model=await queries.DetailAsync(id);return model==null?NotFound():View(model);}
    [Authorize,HttpPost,Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("booking")]public async Task<IActionResult> Hold(CreateReservationDto model)
    {
        model.AppUserId=User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        ModelState.Remove(nameof(model.AppUserId));
        if(!ModelState.IsValid)return BadRequest();
        var hold=await booking.HoldAsync(model,model.AppUserId);return View("BookingSummary",hold);
    }
    [Authorize,HttpPost]public async Task<IActionResult> Confirm(string id,string holdId)
    {
        var reservation=await booking.CommitAsync(id,holdId,User.FindFirstValue(ClaimTypes.NameIdentifier)!);return View("BookingSuccess",reservation);
    }
}

