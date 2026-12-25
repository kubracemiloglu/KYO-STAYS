using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Stayholm.Entities;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using Stayholm.Settings;
namespace Stayholm.Services.Concrete;
public sealed class PortalSettingsService(MongoContext db,IOptions<PhaseTwoOptions> options,ILogger<PortalSettingsService>? logger=null) : IPortalSettingsService
{
    private PortalSettingsDto? snapshot;
    public async Task<PortalSettingsDto> GetAsync()
    {
        if(snapshot!=null)return snapshot;
        List<SiteSetting> rows;
        try{rows=await db.Collection<SiteSetting>(options.Value.Collection("SiteSettings")).Find(x=>x.IsActive).ToListAsync();}
        catch(MongoException ex){logger?.LogWarning("Portal settings unavailable: {FailureType}",ex.GetType().Name);return snapshot=new PortalSettingsDto();}
        var values=rows.Where(x=>x.Key!=null).ToDictionary(x=>x.Key!,x=>LocalizedText.Get(x.Value??"",x.Bodies));
        return snapshot=new PortalSettingsDto{SiteTitle=values.GetValueOrDefault("SiteTitle","KYO STAYS"),DefaultCheckIn=values.GetValueOrDefault("DefaultCheckIn"),DefaultCheckOut=values.GetValueOrDefault("DefaultCheckOut"),NewsletterNotice=values.GetValueOrDefault("NewsletterNotice"),ReservationNotice=values.GetValueOrDefault("ReservationNotice")};
    }
}
