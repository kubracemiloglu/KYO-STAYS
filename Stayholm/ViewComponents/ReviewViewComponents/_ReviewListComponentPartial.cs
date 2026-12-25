using Microsoft.AspNetCore.Mvc;
using MYAcademy_StayholmProject.Services.Abstract;

namespace Stayholm.ViewComponents.ReviewViewComponents
{
    public class _ReviewListComponentPartial: ViewComponent
    {
        private readonly Stayholm.Services.Abstract.IPhaseOneQueryService _queries;

        public _ReviewListComponentPartial(Stayholm.Services.Abstract.IPhaseOneQueryService queries)
        {
            _queries = queries;
        }
        public async Task<IViewComponentResult> InvokeAsync()
        {
            var value = await _queries.ReviewsAsync();
            return View(value);
        }
    }
}
