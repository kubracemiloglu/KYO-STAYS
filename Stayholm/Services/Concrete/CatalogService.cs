using AutoMapper;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Stayholm.Dtos.CatalogDtos;
using Stayholm.Entities;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using Stayholm.Settings;
namespace Stayholm.Services.Concrete;
public sealed class CatalogService(MongoContext db,IOptions<PhaseTwoOptions> options,IMapper mapper) : ICatalogService
{
    private IMongoCollection<T> Collection<T>(string module) where T:CatalogDocument =>db.Collection<T>(options.Value.Collection(CatalogModules.Get(module).Collection));
    public Task<CatalogListDto> ListAsync(string module,int page=1,bool publishedOnly=false,string? query=null)=>module switch{
        "districts"=>List<District>(module,page,publishedOnly,query),"amenities"=>List<Amenity>(module,page,publishedOnly,query),"attractions"=>List<Attraction>(module,page,publishedOnly,query),
        "guides"=>List<TravelGuide>(module,page,publishedOnly,query),"faq"=>List<FAQ>(module,page,publishedOnly,query),"settings"=>List<SiteSetting>(module,page,publishedOnly,query),"content"=>List<SiteContent>(module,page,publishedOnly,query),_=>throw new DomainException("NotFound")};
    private async Task<CatalogListDto> List<T>(string module,int page,bool active,string? query)where T:CatalogDocument
    {
        if(page<1||page>10000||query?.Length>120)throw new DomainException("InvalidForm");
        var b=Builders<T>.Filter;var f=active?b.Eq(x=>x.IsActive,true):b.Empty;
        if(!string.IsNullOrWhiteSpace(query))f&=b.Regex(x=>x.Title,new BsonRegularExpression(System.Text.RegularExpressions.Regex.Escape(query),"i"));
        var items=await Collection<T>(module).Find(f).SortBy(x=>x.SortOrder).ThenBy(x=>x.Title).Skip((page-1)*30).Limit(31).ToListAsync();
        return new CatalogListDto{Module=CatalogModules.Get(module),Items=mapper.Map<List<CatalogDto>>(items.Take(30).ToList()),Page=page,HasNext=items.Count>30};
    }
    public Task<CatalogDto?> FindAsync(string module,string id,bool publishedOnly=false)
    {
        MemberSecurity.Id(id);return module switch{
            "districts"=>Find<District>(module,id,publishedOnly),"amenities"=>Find<Amenity>(module,id,publishedOnly),"attractions"=>Find<Attraction>(module,id,publishedOnly),"guides"=>Find<TravelGuide>(module,id,publishedOnly),
            "faq"=>Find<FAQ>(module,id,publishedOnly),"settings"=>Find<SiteSetting>(module,id,publishedOnly),"content"=>Find<SiteContent>(module,id,publishedOnly),_=>throw new DomainException("NotFound")};
    }
    private async Task<CatalogDto?> Find<T>(string module,string id,bool active)where T:CatalogDocument=>mapper.Map<CatalogDto>(await Collection<T>(module).Find(x=>x.Id==id&&(!active||x.IsActive)).FirstOrDefaultAsync());
    public async Task SaveAsync(string module,CatalogDto dto)
    {
        CatalogModules.Get(module);MemberSecurity.Validate(dto);db.EnsureWritable();
        var cultures=new[]{"tr-TR","en-US","ja-JP"};
        if(dto.IsActive&&(module is "faq" or "guides" or "attractions" or "content")&&string.IsNullOrWhiteSpace(dto.Body)&&!dto.Bodies.Values.Any(x=>!string.IsNullOrWhiteSpace(x)))throw new DomainException("InvalidForm");
        if(!SafeImage.IsAllowed(dto.ImageUrl)||dto.Titles.Count>3||dto.Bodies.Count>3||dto.Titles.Any(x=>!cultures.Contains(x.Key)||x.Value?.Length>180)||dto.Bodies.Any(x=>!cultures.Contains(x.Key)||x.Value?.Length>20000))throw new DomainException("InvalidForm");
        if(module=="districts")
        {
            if(dto.Kind is not ("OfficialWard" or "TouristArea"))throw new DomainException("InvalidDistrictKind");
            if(dto.ParentDistrictId==dto.Id && dto.Id!=null)throw new DomainException("InvalidReference");
            if(dto.Kind=="OfficialWard" && (dto.ParentDistrictId!=null||dto.WardIds.Count>0))throw new DomainException("InvalidReference");
            if(dto.ParentDistrictId!=null && (await FindAsync("districts",dto.ParentDistrictId,true))?.Kind!="OfficialWard")throw new DomainException("InvalidReference");
            dto.WardIds=dto.WardIds.Distinct().ToList();
            if(dto.WardIds.Count>20||dto.WardIds.Any(x=>!ObjectId.TryParse(x,out _)))throw new DomainException("InvalidReference");
            if(dto.WardIds.Count>0)
            {
                var wards=await Collection<District>("districts").Find(Builders<District>.Filter.In(x=>x.Id,dto.WardIds)&Builders<District>.Filter.Eq(x=>x.Kind,"OfficialWard")&Builders<District>.Filter.Eq(x=>x.IsActive,true)).CountDocumentsAsync();
                if(wards!=dto.WardIds.Count)throw new DomainException("InvalidReference");
            }
        }
        if(dto.Latitude.HasValue!=dto.Longitude.HasValue)throw new DomainException("InvalidCoordinates");
        if(dto.DistrictId!=null && await FindAsync("districts",dto.DistrictId,true)==null)throw new DomainException("InvalidReference");
        if(module is "settings" or "content")
        {
            if(string.IsNullOrEmpty(dto.Key)||module=="settings"&&!CatalogModules.SettingKeys.Contains(dto.Key))throw new DomainException("InvalidSetting");
            if(module=="settings" && dto.Key=="ContactEmail"&&!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(dto.Value))throw new DomainException("InvalidForm");
            if(module=="settings" && (dto.Key is "DefaultCheckIn" or "DefaultCheckOut") && !TimeOnly.TryParseExact(dto.Value,"HH:mm",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out _))throw new DomainException("InvalidForm");
        }
        switch(module){case "districts":await Save<District>(module,dto);break;case "amenities":await Save<Amenity>(module,dto);break;case "attractions":await Save<Attraction>(module,dto);break;case "guides":await Save<TravelGuide>(module,dto);break;case "faq":await Save<FAQ>(module,dto);break;case "settings":await Save<SiteSetting>(module,dto);break;case "content":await Save<SiteContent>(module,dto);break;}
    }
    private async Task Save<T>(string module,CatalogDto dto)where T:CatalogDocument,new()
    {
        var collection=Collection<T>(module);
        if(module is "settings" or "content")await collection.Indexes.CreateOneAsync(new CreateIndexModel<T>(Builders<T>.IndexKeys.Ascending(x=>x.Key),new CreateIndexOptions{Unique=true,Name="ContentKey_unique"}));
        var entity=mapper.Map<T>(dto);entity.UpdatedUtc=DateTime.UtcNow;
        if(string.IsNullOrEmpty(dto.Id)){entity.Id=ObjectId.GenerateNewId().ToString();entity.Version=1;await collection.InsertOneAsync(entity);return;}
        var b=Builders<T>.Filter;var f=b.Eq(x=>x.Id,dto.Id)&(dto.Version==0?b.Eq(x=>x.Version,0)|b.Exists("Version",false):b.Eq(x=>x.Version,dto.Version));
        var u=Builders<T>.Update.Set(x=>x.Title,entity.Title).Set(x=>x.Body,entity.Body).Set(x=>x.Titles,entity.Titles).Set(x=>x.Bodies,entity.Bodies).Set(x=>x.IsActive,entity.IsActive).Set(x=>x.SortOrder,entity.SortOrder)
            .Set(x=>x.ImageUrl,entity.ImageUrl).Set(x=>x.Kind,entity.Kind).Set(x=>x.DistrictId,entity.DistrictId).Set(x=>x.ParentDistrictId,entity.ParentDistrictId).Set(x=>x.Latitude,entity.Latitude).Set(x=>x.Longitude,entity.Longitude)
            .Set(x=>x.Key,entity.Key).Set(x=>x.Value,entity.Value).Set(x=>x.WardIds,entity.WardIds).Set(x=>x.UpdatedUtc,entity.UpdatedUtc).Inc(x=>x.Version,1);
        if((await collection.UpdateOneAsync(f,u)).MatchedCount==0)throw new DomainException("ConcurrentChange");
    }
    public async Task DeleteAsync(string module,string id,long version)
    {
        db.EnsureWritable();MemberSecurity.Id(id);
        if(module=="districts")
        {
            if(await db.Collection<MYAcademy_AirbnbProject.Entities.House>(db.Settings.HouseCollectionName).Find(x=>x.DistrictId==id).AnyAsync()
                ||await Collection<District>("districts").Find(x=>x.ParentDistrictId==id||x.WardIds.Contains(id)).AnyAsync()
                ||await Collection<Attraction>("attractions").Find(x=>x.DistrictId==id).AnyAsync()
                ||await Collection<TravelGuide>("guides").Find(x=>x.DistrictId==id).AnyAsync())throw new DomainException("DistrictInUse");
        }
        if(module=="amenities"&&await db.Collection<MYAcademy_AirbnbProject.Entities.House>(db.Settings.HouseCollectionName).Find(x=>x.AmenityIds.Contains(id)).AnyAsync())throw new DomainException("AmenityInUse");
        switch(module){case "districts":await Delete<District>(module,id,version);break;case "amenities":await Delete<Amenity>(module,id,version);break;case "attractions":await Delete<Attraction>(module,id,version);break;case "guides":await Delete<TravelGuide>(module,id,version);break;case "faq":await Delete<FAQ>(module,id,version);break;case "settings":await Delete<SiteSetting>(module,id,version);break;case "content":await Delete<SiteContent>(module,id,version);break;default:throw new DomainException("NotFound");}
    }
    private async Task Delete<T>(string module,string id,long version)where T:CatalogDocument
    {
        if((await Collection<T>(module).DeleteOneAsync(x=>x.Id==id&&x.Version==version)).DeletedCount!=1)throw new DomainException("ConcurrentChange");
    }
}

