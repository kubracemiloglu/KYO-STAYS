using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stayholm.Dtos.ReservationDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using System.Security.Claims;
namespace Stayholm.Controllers;
[Authorize(Roles="Admin"),ValidObjectId]
public class ReservationController(IReservationService reservationService,IHouseService houses,IAppUserService users,IBookingService booking) : Controller
{
    private readonly IReservationService _reservationService=reservationService;
    public async Task<IActionResult> ReservationList()=>View(await _reservationService.GetAllReservationsAsync());
    [HttpGet]public async Task<IActionResult> Quote(string houseId,DateTime checkInDate,DateTime checkOutDate,int guestCount,[FromServices] Microsoft.Extensions.Localization.IStringLocalizer<Stayholm.SharedResource> text)
    {
        if(!MongoDB.Bson.ObjectId.TryParse(houseId,out _))return BadRequest(new{message=text["InvalidReference"].Value});
        try{
            var house=await houses.GetHouseByIdAsync(houseId);if(house==null)return NotFound(new{message=text["NotFound"].Value});
            var total=BookingRules.Calculate(checkInDate,checkOutDate,guestCount,house.GuestCapacity,house.PricePerNight,BookingRules.TokyoToday);
            var available=await booking.IsAvailableAsync(houseId,checkInDate,checkOutDate);
            return Json(new{total,available,message=text[available?"TotalPrice":"DatesUnavailable"].Value+(available?": "+LocalizedText.Yen(total):"")});
        }catch(DomainException ex){return BadRequest(new{message=text[ex.Code].Value});}
    }
    private async Task Choices(){ViewBag.Houses=await houses.GetAllHousesAsync();ViewBag.Users=await users.GetAllAppUsersAsync();}
    [HttpGet]public async Task<IActionResult> CreateReservation(){await Choices();return View(new CreateReservationDto{CheckInDate=BookingRules.TokyoToday.AddDays(1),CheckOutDate=BookingRules.TokyoToday.AddDays(2),GuestCount=1});}
    [HttpPost]public async Task<IActionResult> CreateReservation(CreateReservationDto model)
    {
        if(!ModelState.IsValid){await Choices();return View(model);}
        await _reservationService.CreateReservationAsync(model);return RedirectToAction(nameof(ReservationList));
    }
    public async Task<IActionResult> Details(string id)
    {
        var row=await _reservationService.GetByIdReservationAsync(id);return row==null?NotFound():View(row);
    }
    [HttpPost]public async Task<IActionResult> UpdateStatus(string id,string status){await booking.ChangeStatusAsync(id,status,User.FindFirstValue(ClaimTypes.NameIdentifier)!);return RedirectToAction(nameof(ReservationList));}
    [HttpPost]public async Task<IActionResult> DeleteReservation(string id){await _reservationService.DeleteReservationAsync(id);return RedirectToAction(nameof(ReservationList));}
}

