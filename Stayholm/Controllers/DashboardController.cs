using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
namespace Stayholm.Controllers;
[Authorize(Roles="Admin")]
public class DashboardController(IPhaseOneQueryService queries) : Controller
{
    public async Task<IActionResult> Index(DateTime? from,DateTime? to)
    {
        var start=(from??DateTime.UtcNow.Date.AddDays(-30)).Date;
        var end=(to??DateTime.UtcNow.Date).Date.AddDays(1);
        if(end<=start||(end-start).TotalDays>366)throw new DomainException("InvalidDates");
        return View(await queries.DashboardAsync(start,end));
    }
}

