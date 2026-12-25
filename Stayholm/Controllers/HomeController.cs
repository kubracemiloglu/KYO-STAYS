using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Stayholm.Models;

namespace Stayholm.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public async Task<IActionResult> Index([Microsoft.AspNetCore.Mvc.FromServices] Stayholm.Services.Abstract.IPhaseOneQueryService queries)
        {
            return View(await queries.SearchAsync(new Stayholm.Models.HouseSearchModel()));
        }

        public IActionResult Privacy()
        {
            return View();
        }
        public IActionResult StatusCodePage(int statusCode)
        {
            Response.StatusCode=statusCode;
            return View("StatusCodePage",statusCode);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
