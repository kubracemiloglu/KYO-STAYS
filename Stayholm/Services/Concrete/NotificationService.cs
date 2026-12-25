using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using Stayholm.Settings;
namespace Stayholm.Services.Concrete;
public sealed class NotificationService(MongoContext db,IOptions<PhaseTwoOptions> options,IEmailService? email=null) : INotificationService
{
    private IMongoCollection<Notification> Notes=>db.Collection<Notification>(options.Value.Collection("Notifications"));
    internal async Task<HashSet<string>> ExistingAsync(string[] ids, CancellationToken ct) =>
        (await Notes.Find(Builders<Notification>.Filter.In(x => x.NotificationId, ids))
            .Project(x => x.NotificationId).ToListAsync(ct)).ToHashSet();

    public async Task PublishCustomAsync(Stayholm.Dtos.EngagementDtos.PublishNotificationDto dto)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();
        if(dto.Messages.Count>3||dto.Messages.Any(x=>x.Key is not ("tr-TR" or "en-US" or "ja-JP")||x.Value?.Length>1000))throw new DomainException("InvalidForm");
        if(!await db.Collection<AppUser>(db.Settings.AppUserCollectionName).Find(x=>x.AppUserId==dto.AppUserId&&x.IsActive).AnyAsync())throw new DomainException("InvalidReference");
        var id=dto.AppUserId+":manual:"+dto.OperationId;
        try{await Notes.UpdateOneAsync(x=>x.NotificationId==id,Builders<Notification>.Update.SetOnInsert(x=>x.AppUserId,dto.AppUserId).SetOnInsert(x=>x.MessageKey,"PlatformNotice").SetOnInsert(x=>x.Message,dto.Message).SetOnInsert(x=>x.Messages,dto.Messages).SetOnInsert(x=>x.LocalUrl,"/Member/Notifications").SetOnInsert(x=>x.CreatedUtc,DateTime.UtcNow),new UpdateOptions{IsUpsert=true});}
        catch(MongoWriteException ex)when(ex.WriteError.Category==ServerErrorCategory.DuplicateKey){}
    }
    public async Task<List<Notification>> ListAsync(string owner,int page=1)
    {
        MemberSecurity.Id(owner);if(page<1||page>10000)throw new DomainException("InvalidForm");
        return await Notes.Find(x=>x.AppUserId==owner).SortByDescending(x=>x.CreatedUtc).Skip((page-1)*50).Limit(50).ToListAsync();
    }
    public async Task MarkReadAsync(string owner,string id)
    {
        db.EnsureWritable();MemberSecurity.Id(owner);
        if(string.IsNullOrWhiteSpace(id)||id.Length>200)throw new DomainException("InvalidForm");
        if((await Notes.UpdateOneAsync(x=>x.NotificationId==id&&x.AppUserId==owner,Builders<Notification>.Update.Set(x=>x.ReadUtc,DateTime.UtcNow))).MatchedCount==0)throw new DomainException("NotFound");
    }
    public async Task PublishAsync(string eventId,string owner,string key,string url,string status="")
    {
        db.EnsureWritable();MemberSecurity.Id(owner);
        if(!url.StartsWith('/')||url.StartsWith("//")||url.Contains('\\'))throw new DomainException("InvalidForm");
        var id=owner+":"+eventId;
        try{var update=await Notes.UpdateOneAsync(x=>x.NotificationId==id,Builders<Notification>.Update.SetOnInsert(x=>x.AppUserId,owner).SetOnInsert(x=>x.MessageKey,key).SetOnInsert(x=>x.LocalUrl,url).SetOnInsert(x=>x.StatusKey,status).SetOnInsert(x=>x.CreatedUtc,DateTime.UtcNow),new UpdateOptions{IsUpsert=true});
            if(email!=null&&update.UpsertedId!=null&&key=="BookingNotification"){
                var u=await db.Collection<AppUser>(db.Settings.AppUserCollectionName).Find(x=>x.AppUserId==owner&&x.IsActive&&x.IsEmailConfirmed&&x.Preferences.EmailNotifications).Project(x=>new{x.Email,x.Preferences.Culture}).FirstOrDefaultAsync();
                if(u!=null)await email.QueueAsync(new Stayholm.Dtos.MemberDtos.EmailEnvelope(u.Email,"booking",new Uri(new Uri(options.Value.PublicBaseUrl),url).AbsoluteUri,u.Culture,DateTime.UtcNow.AddDays(2),status,id));
            }
        }
        catch(MongoWriteException ex)when(ex.WriteError.Category==ServerErrorCategory.DuplicateKey){}
    }
}


