using Microsoft.AspNetCore.Mvc;

namespace Stayholm.ViewComponents.AdminLayoutViewComponents
{
    public class _AdminLayoutSvgIconComponentPartial: ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}
