using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stayholm.Dtos.CategoryDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
namespace Stayholm.Controllers;
[Authorize(Roles="Admin"),ValidObjectId]
public class CategoryController(ICategoryService categoryService,MongoContext db) : Controller
{
    private readonly ICategoryService _categoryService=categoryService;
    [HttpGet] public IActionResult CreateCategory()=>View(new CreateCategoryDto{IsActive=true});
    [HttpPost] public async Task<IActionResult> CreateCategory(CreateCategoryDto model)
    {
        if(!ModelState.IsValid)return View(model);
        await _categoryService.CreateCategoryAsync(model);return RedirectToAction(nameof(CategoryList));
    }
    public async Task<IActionResult> CategoryList()
    {
        var houses=await db.Collection<House>(db.Settings.HouseCollectionName).Find(FilterDefinition<House>.Empty).Project(x=>x.CategoryId).ToListAsync();
        ViewBag.HouseCounts=houses.GroupBy(x=>x).ToDictionary(x=>x.Key,x=>x.Count());
        return View(await _categoryService.GetAllCategoriesAsync());
    }
    [HttpGet]public async Task<IActionResult> UpdateCategory(string id)
    {
        var dto=await _categoryService.GetCategoryByIdAsync(id);if(dto==null)return NotFound();
        return View(new UpdateCategoryDto{CategoryId=dto.CategoryId,CategoryName=dto.CategoryName,CategoryIcon=dto.CategoryIcon,IsActive=dto.IsActive,ImageUrl=dto.ImageUrl,SortOrder=dto.SortOrder,LocalizedNames=dto.LocalizedNames});
    }
    [HttpPost]public async Task<IActionResult> UpdateCategory(UpdateCategoryDto model)
    {
        if(!ModelState.IsValid)return View(model);
        await _categoryService.UpdateCategoryAsync(model);return RedirectToAction(nameof(CategoryList));
    }
    [HttpPost]public async Task<IActionResult> DeleteCategory(string id){await _categoryService.DeleteCategoryAsync(id);return RedirectToAction(nameof(CategoryList));}
}

