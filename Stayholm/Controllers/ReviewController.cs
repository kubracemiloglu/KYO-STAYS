using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_StayholmProject.Services.Abstract;
using Stayholm.Dtos.ReviewDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using Stayholm.Services.Concrete;
namespace Stayholm.Controllers;
[Authorize(Roles="Admin"),ValidObjectId]
public class ReviewController(IReviewService reviewService,IReservationService reservations) : Controller
{
    private readonly IReviewService _reviewService=reviewService;
    public IActionResult ReviewList()=>View();
    private async Task Choices(){ViewBag.Reservations=(await reservations.GetAllReservationsAsync()).Where(x=>x.Status=="Completed").ToList();}
    [HttpGet]public async Task<IActionResult> CreateReview(){await Choices();return View(new CreateReviewDto());}
    [HttpPost]public async Task<IActionResult> CreateReview(CreateReviewDto model)
    {
        var reservation=await reservations.GetByIdReservationAsync(model.ReservationId);
        if(reservation!=null){model.HouseId=reservation.HouseId;model.AppUserId=reservation.AppUserId;ModelState.Remove(nameof(model.HouseId));ModelState.Remove(nameof(model.AppUserId));}
        if(!ModelState.IsValid){await Choices();return View(model);}
        await _reviewService.CreateReviewAsync(model);return RedirectToAction(nameof(ReviewList));
    }
    [HttpPost]public async Task<IActionResult> Moderate(string id,string status,string? reply,long version){await _reviewService.ModerateVersionedAsync(id,status,reply,version);return RedirectToAction(nameof(ReviewList));}
    [HttpPost]public async Task<IActionResult> DeleteReview(string id){await _reviewService.DeleteReviewAsync(id);return RedirectToAction(nameof(ReviewList));}
}

