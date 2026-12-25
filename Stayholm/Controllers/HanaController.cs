using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using Stayholm.Services.Integrations;
using Microsoft.Extensions.Localization;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
namespace Stayholm.Controllers;
[EnableRateLimiting("hana"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class HanaController(Concierge service,HanaHistory history,Gemini gemini,IStringLocalizer<SharedResource> t):Controller
{
    string Owner=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public async Task<IActionResult> Index(){
        ViewBag.Ready=gemini.Ready;
        return View(User.Identity?.IsAuthenticated==true?await history.List(Owner):new List<HanaTurn>());
    }
    [HttpPost] public async Task<IActionResult> Ask(string message,string thread,CancellationToken ct){
        if(!ModelState.IsValid||!Gemini.Safe(message)||!Guid.TryParse(thread,out _))return BadRequest();
        if(!gemini.Ready)return StatusCode(503,new{ready=false});
        bool member=User.Identity?.IsAuthenticated==true;
        var prior=member?await history.Recent(Owner,thread):null;
        var result=await service.Ask(message,prior?.Filters??"",ct);
        if(result==null)return StatusCode(503,new{ready=false});
        var turn=result.Value.Turn;
        if(member){turn.Owner=Owner;turn.Thread=thread;await history.Add(turn);}
        return Json(new{turn.Answer,turn.Plan,turn.Districts,id=member?turn.Id:null,cards=result.Value.Cards});
    }
    [Authorize,HttpPost]public async Task<IActionResult> Save(string id,string plan,long version){
        if(!ModelState.IsValid||!await history.Save(Owner,id,version,plan))return Conflict();
        return RedirectToAction("Index","Hana",null,"turn-"+id);
    }
    [Authorize]public async Task<IActionResult> PlanPdf(string id,CancellationToken ct){
        var turn=await history.Get(Owner,id);
        if(turn==null||string.IsNullOrEmpty(turn.Plan))return NotFound();
        return await Pdf("HANA · Kyoto\n"+turn.Plan,ct);
    }
    [Authorize]public async Task<IActionResult> BookingPdf(string id,[FromServices]IMemberService member,CancellationToken ct){
        var r=await member.TripAsync(Owner,id);
        return await Pdf($"{r.ReservationCode}\n{r.HouseTitle}\n{r.CheckInDate:yyyy-MM-dd} → {r.CheckOutDate:yyyy-MM-dd}\n{t["Guests"]} · {r.GuestCount}\n{t[r.Status]} · {r.TotalPrice:N0} JPY\n{t["SimulationNotice"]}",ct);
    }
    async Task<IActionResult> Pdf(string body,CancellationToken ct){
        try{return File(await Documents.Pdf(body,ct),"application/pdf","KyoStays.pdf");}
        catch(Exception e)when(e is IOException or InvalidOperationException or OperationCanceledException or System.ComponentModel.Win32Exception){return StatusCode(503);}
    }
    [Authorize(Roles="Admin")] public async Task<IActionResult> Calendar([FromServices]IReservationService reservations,DateTime? month){
        var date=month??BookingRules.TokyoToday;
        if(!ModelState.IsValid||date.Year is <1901 or >2200)return BadRequest();
        var first=new DateTime(date.Year,date.Month,1);
        ViewBag.First=first;
        return View((await reservations.GetAllReservationsAsync()).Where(x=>x.Status!="Cancelled"&&x.CheckInDate<first.AddMonths(1)&&x.CheckOutDate>first).ToList());
    }
    [Authorize(Roles="Admin")] public async Task<IActionResult> Workbook([FromServices]IReservationService reservations)=>
        File(Documents.Excel(await reservations.GetAllReservationsAsync()),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","KyoStays.xlsx");
    [Authorize(Roles="Admin")] public IActionResult Settings(){ViewBag.ModelName=gemini.Model;return View(gemini.Ready);}
}
[EnableRateLimiting("publicforms")]
public class KyotoController:Controller
{
    public async Task<IActionResult> Conditions([FromServices]TravelData data,[FromServices]MongoContext db){
        var weather=data.Forecast();var rates=data.Rates();
        var owner=User.FindFirstValue(ClaimTypes.NameIdentifier);
        var currency=owner==null?null:await db.Collection<AppUser>(db.Settings.AppUserCollectionName).Find(u=>u.AppUserId==owner).Project(u=>u.Preferences.DisplayCurrency).FirstOrDefaultAsync();
        return Json(new{weather=await weather,rates=await rates,currency});
    }
    public async Task<IActionResult> Calendar(string id,[FromServices]CalendarReader reader,[FromServices]IPhaseOneQueryService query){
        if(await query.DetailAsync(id)==null)return NotFound();
        return Json(new{today=BookingRules.TokyoToday.ToString("yyyy-MM-dd"),busy=await reader.Occupied(id)});
    }
    public async Task<IActionResult> Points([FromServices]ICatalogService catalog){
        var places=(await catalog.ListAsync("attractions",1,true)).Items;
        var wards=(await catalog.ListAsync("districts",1,true)).Items.ToDictionary(w=>w.Id!);
        return Json(places.Select(x=>new{name=LocalizedText.Get(x.Title,x.Titles),x.Latitude,x.Longitude,ward=wards.GetValueOrDefault(x.DistrictId??"")?.Title}));
    }
}
