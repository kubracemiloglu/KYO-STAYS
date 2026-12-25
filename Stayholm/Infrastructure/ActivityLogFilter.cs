using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MYAcademy_AirbnbProject.Entities;
using System.Security.Claims;
namespace Stayholm.Infrastructure;
public sealed class ActivityLogFilter(MongoContext db,ILogger<ActivityLogFilter> logger) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context,ActionExecutionDelegate next)
    {
        var result=await next();
        if(!HttpMethods.IsPost(context.HttpContext.Request.Method)||context.HttpContext.User.Identity?.IsAuthenticated!=true||!context.ModelState.IsValid||result.Exception!=null||result.Result is not (RedirectToActionResult or ViewResult))return;
        var controller=context.ActionDescriptor.RouteValues["controller"];
        if(controller=="Culture")return;
        try{db.EnsureWritable();await db.Collection<ActivityLog>(db.Settings.ActivityLogCollectionName).InsertOneAsync(new ActivityLog{Action=controller+"."+context.ActionDescriptor.RouteValues["action"],ActorId=context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)??""});}
        catch(Exception ex){logger.LogWarning("Activity log write failed: {FailureType}",ex.GetType().Name);}
    }
}
