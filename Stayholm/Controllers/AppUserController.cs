using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Infrastructure;
using Stayholm.Models;
using Stayholm.Services.Abstract;
namespace Stayholm.Controllers;
[Authorize(Roles="Admin"),ValidObjectId]
public class AppUserController(IAppUserService users,IAccountService accounts,IReservationService reservations,IPhaseOneQueryService queries) : Controller
{
    public async Task<IActionResult> AppUserList()=>View(await users.GetAllAppUsersAsync());
    [HttpGet]public IActionResult CreateAppUser()=>View("Edit",new UserEditModel());
    [HttpGet]public async Task<IActionResult> UpdateAppUser(string id)
    {
        var user=await users.GetAppUserByIdAsync(id);if(user==null)return NotFound();
        return View("Edit",new UserEditModel{AppUserId=id,Name=user.Name,Surname=user.Surname,Email=user.Email,Role=user.Role??"Customer",IsActive=user.IsActive});
    }
    [HttpPost]public async Task<IActionResult> Save(UserEditModel model)
    {
        if(!ModelState.IsValid)return View("Edit",model);
        await accounts.SaveAsync(model);return RedirectToAction(nameof(AppUserList));
    }
    public async Task<IActionResult> Details(string id)
    {
        var user=await users.GetAppUserByIdAsync(id);if(user==null)return NotFound();
        ViewBag.Reservations=(await reservations.GetAllReservationsAsync()).Where(x=>x.AppUserId==id).ToList();
        ViewBag.Reviews=(await queries.ReviewsAsync()).Where(x=>x.AppUserId==id).ToList();return View(user);
    }
}

