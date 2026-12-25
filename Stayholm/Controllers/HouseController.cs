using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stayholm.Dtos.HouseDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
namespace Stayholm.Controllers;
[Authorize(Roles="Admin"),ValidObjectId]
public class HouseController(IHouseService houses,ICategoryService categories,IMapper mapper,ICatalogService catalog) : Controller
{
    public async Task<IActionResult> HouseList()=>View(await houses.GetAllHousesAsync());
    private async Task Choices(){ViewBag.Categories=await categories.GetAllCategoriesAsync();ViewBag.Districts=(await catalog.ListAsync("districts")).Items;ViewBag.ManagedAmenities=(await catalog.ListAsync("amenities")).Items;}
    [HttpGet] public async Task<IActionResult> CreateHouse(){await Choices();return View(new CreateHouseDto{City="Kyoto",IsActive=true,Amenities=[],ImageUrls=[]});}
    [HttpPost] public async Task<IActionResult> CreateHouse(CreateHouseDto model)
    {
        if(model.DistrictId!=null){var district=await catalog.FindAsync("districts",model.DistrictId,true);if(district!=null){model.District=district.Title;ModelState.Remove(nameof(model.District));}}
        if(!ModelState.IsValid){await Choices();return View(model);}
        await houses.CreateHouseAsync(model);return RedirectToAction(nameof(HouseList));
    }
    [HttpGet] public async Task<IActionResult> UpdateHouse(string id)
    {
        var house=await houses.GetHouseByIdAsync(id);if(house==null)return NotFound();await Choices();
        var model=mapper.Map<UpdateHouseDto>(mapper.Map<MYAcademy_AirbnbProject.Entities.House>(house));return View(model);
    }
    [HttpPost] public async Task<IActionResult> UpdateHouse(UpdateHouseDto model)
    {
        if(model.DistrictId!=null){var district=await catalog.FindAsync("districts",model.DistrictId,true);if(district!=null){model.District=district.Title;ModelState.Remove(nameof(model.District));}}
        if(!ModelState.IsValid){await Choices();return View(model);}
        await houses.UpdateHouseAsync(model);return RedirectToAction(nameof(HouseList));
    }
    [HttpPost] public async Task<IActionResult> DeleteHouse(string id){await houses.DeleteHouseAsync(id);return RedirectToAction(nameof(HouseList));}
}

