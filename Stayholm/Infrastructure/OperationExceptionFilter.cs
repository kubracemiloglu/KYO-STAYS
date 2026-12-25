using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Localization;
using MongoDB.Driver;
namespace Stayholm.Infrastructure;
public sealed class OperationExceptionFilter(IStringLocalizer<SharedResource> text,ILogger<OperationExceptionFilter> logger) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var code=context.Exception switch {DomainException d=>d.Code,MongoWriteException m when m.WriteError.Category==ServerErrorCategory.DuplicateKey=>"DuplicateRecord",MongoException=>"DatabaseUnavailable",_=>null};
        if(code==null)return;
        logger.LogWarning("Operation failed: {Code}",code);
        context.Result=new ViewResult{ViewName="OperationError",StatusCode=code switch{"DatabaseUnavailable"=>503,"NotFound"=>404,"AccessDenied"=>403,_=>400},ViewData=new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary(new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(),context.ModelState){Model=text[code].Value}};
        context.ExceptionHandled=true;
    }
}

