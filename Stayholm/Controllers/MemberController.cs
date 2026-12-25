using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Stayholm.Dtos.MemberDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using System.Globalization;
using System.Security.Claims;
namespace Stayholm.Controllers;
[Authorize]
public class MemberController(IMemberService members,IMembershipService membership,ICancellationService cancellations,INotificationService notifications) : Controller
{
    private string Owner=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public async Task<IActionResult> Index()=>View(await members.OverviewAsync(Owner));
    public async Task<IActionResult> Trips(string filter="all",int page=1)=>View(await members.TripsAsync(Owner,filter,page));
    public async Task<IActionResult> Trip(string id)=>View(await members.TripAsync(Owner,id));
    [HttpGet]public async Task<IActionResult> Profile()=>View(await membership.ProfileAsync(Owner));
    [HttpPost]public async Task<IActionResult> Profile(ProfileDto model)
    {
        if(!ModelState.IsValid)return View(model);await membership.SaveProfileAsync(Owner,model);TempData["MemberNotice"]="ProfileSaved";return RedirectToAction(nameof(Profile));
    }
    [HttpGet]public async Task<IActionResult> Preferences()=>View(await membership.PreferencesAsync(Owner));
    [HttpPost]public async Task<IActionResult> Preferences(PreferencesDto model)
    {
        if(!ModelState.IsValid)return View(model);await membership.SavePreferencesAsync(Owner,model);
        Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(model.Culture)),new CookieOptions{HttpOnly=true,IsEssential=true,Secure=Request.IsHttps,SameSite=SameSiteMode.Lax,Expires=DateTimeOffset.UtcNow.AddYears(1)});
        TempData["MemberNotice"]="PreferencesSaved";return RedirectToAction(nameof(Preferences));
    }
    [HttpGet]public async Task<IActionResult> Security(){ViewBag.SecurityEvents=await members.SecurityEventsAsync(Owner);return View(new PasswordChangeDto());}
    [HttpPost,EnableRateLimiting("account")]public async Task<IActionResult> Security(PasswordChangeDto model)
    {
        if(!ModelState.IsValid)return View(model);await membership.ChangePasswordAsync(Owner,model);await HttpContext.SignOutAsync();return View("~/Views/Account/AccountNotice.cshtml","PasswordResetDone");
    }
    [HttpPost]public async Task<IActionResult> RevokeSessions(){await membership.RevokeSessionsAsync(Owner);await HttpContext.SignOutAsync();return RedirectToAction("Login","Account");}
    [HttpGet]public IActionResult ChangeEmail()=>View(new EmailChangeDto());
    [HttpPost,EnableRateLimiting("account")]public async Task<IActionResult> ChangeEmail(EmailChangeDto model)
    {
        if(!ModelState.IsValid)return View(model);await membership.RequestEmailChangeAsync(Owner,model,CultureInfo.CurrentUICulture.Name);return View("~/Views/Account/AccountNotice.cshtml","EmailRequestRecorded");
    }
    public async Task<IActionResult> Favorites()=>View(await members.FavoritesAsync(Owner));
    [HttpPost]public async Task<IActionResult> Favorite(string houseId,bool add,string? returnUrl)
    {
        await members.SetFavoriteAsync(Owner,houseId,add);return Url.IsLocalUrl(returnUrl)?LocalRedirect(returnUrl!):RedirectToAction(nameof(Favorites));
    }
    public async Task<IActionResult> Comparison()=>View(await members.ComparisonAsync(Owner));
    [HttpPost]public async Task<IActionResult> Compare(string houseId,bool add)
    {
        await members.SetComparisonAsync(Owner,houseId,add);return RedirectToAction(nameof(Comparison));
    }
    public async Task<IActionResult> Reviews()=>View(await members.ReviewsAsync(Owner));
    [HttpGet]public async Task<IActionResult> Review(string? id,string? reservationId)
    {
        if(id==null){var trip=await members.TripAsync(Owner,reservationId??"");if(trip.ExistingReviewId!=null)return RedirectToAction(nameof(Review),new{id=trip.ExistingReviewId});return View(new MemberReviewDto{ReservationId=trip.ReservationId,Rating=5});}
        var review=await members.ReviewAsync(Owner,id);ViewBag.ReviewId=id;return View(new MemberReviewDto{ReservationId=review.ReservationId,Rating=review.Rating,Comment=review.Comment,Version=review.ReviewVersion});
    }
    [HttpPost]public async Task<IActionResult> Review(MemberReviewDto model,string? id)
    {
        ViewBag.ReviewId=id;if(!ModelState.IsValid)return View(model);await members.SaveReviewAsync(Owner,id,model);return RedirectToAction(nameof(Reviews));
    }
    [HttpPost]public async Task<IActionResult> DeleteReview(string id,long version){await members.DeleteReviewAsync(Owner,id,version);return RedirectToAction(nameof(Reviews));}
    public async Task<IActionResult> Cancellations()=>View(await members.CancellationsAsync(Owner));
    [HttpPost]public async Task<IActionResult> RequestCancellation(string id,string reason)
    {
        MemberSecurity.Id(id);await cancellations.RequestAsync(id,reason,Owner,false);return RedirectToAction(nameof(Cancellations));
    }
    public async Task<IActionResult> Notifications(int page=1)=>View(await notifications.ListAsync(Owner,page));
    [HttpPost]public async Task<IActionResult> ReadNotification(string id){await notifications.MarkReadAsync(Owner,id);return RedirectToAction(nameof(Notifications));}
}

