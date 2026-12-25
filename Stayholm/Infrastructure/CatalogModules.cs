using Stayholm.Dtos.CatalogDtos;
namespace Stayholm.Infrastructure;
public static class CatalogModules
{
    public static readonly CatalogModule[] All=[
        new("districts","Districts","KyotoDistricts",true,false,true,false),
        new("amenities","Amenities","Amenities",false,false,false,false),
        new("attractions","Attractions","Attractions",true,true,true,false),
        new("guides","TravelGuides","TravelGuides",true,true,false,false),
        new("faq","FAQs","FAQ",true,false,false,false),
        new("settings","SiteSettings","SiteSettings",false,false,false,true),
        new("content","SiteContents","SiteContent",true,false,false,true)];
    public static CatalogModule Get(string slug)=>All.SingleOrDefault(x=>x.Slug==slug)??throw new DomainException("NotFound");
    public static readonly string[] SettingKeys=["SiteTitle","ContactEmail","SupportPhone","DefaultCheckIn","DefaultCheckOut","NewsletterNotice","ReservationNotice"];
}

