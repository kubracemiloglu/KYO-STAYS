using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stayholm.Dtos.CatalogDtos;
using Stayholm.Services.Abstract;
namespace Stayholm.Controllers;
[Authorize(Roles="Admin")]
public class CatalogController(ICatalogService catalog) : Controller
{
    public async Task<IActionResult> Index(string module,int page=1,string? query=null){ViewBag.Query=query;return View(await catalog.ListAsync(module,page,false,query));}
    private async Task<CatalogEditDto> Model(string module,CatalogDto dto)=>new(){Module=Stayholm.Infrastructure.CatalogModules.Get(module),Item=dto,Districts=(await catalog.ListAsync("districts",1,false)).Items};
    [HttpGet]public async Task<IActionResult> Edit(string module,string? id)
    {
        var dto=id==null?new CatalogDto{Kind=module=="districts"?"TouristArea":""}:await catalog.FindAsync(module,id)??throw new Stayholm.Infrastructure.DomainException("NotFound");return View(await Model(module,dto));
    }
    [HttpPost]public async Task<IActionResult> Edit(string module,[Bind(Prefix="Item")]CatalogDto item)
    {
        if(!ModelState.IsValid)return View(await Model(module,item));await catalog.SaveAsync(module,item);return RedirectToAction(nameof(Index),new{module});
    }
    [HttpPost]public async Task<IActionResult> Delete(string module,string id,long version){await catalog.DeleteAsync(module,id,version);return RedirectToAction(nameof(Index),new{module});}
}

