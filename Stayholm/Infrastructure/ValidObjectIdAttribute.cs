using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MongoDB.Bson;
namespace Stayholm.Infrastructure;
public sealed class ValidObjectIdAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if(context.ActionArguments.TryGetValue("id",out var id) && (id is not string value || !ObjectId.TryParse(value,out _)))context.Result=new NotFoundResult();
    }
}
