using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Entities;
using Stayholm.Dtos.EngagementDtos;
using Stayholm.Dtos.MemberDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using Stayholm.Settings;
namespace Stayholm.Services.Concrete;
public sealed class EngagementService(MongoContext db,IOptions<PhaseTwoOptions> options,IEmailService email,TimeProvider clock) : IEngagementService
{
    private IMongoCollection<ContactMessage> Contacts=>db.Collection<ContactMessage>(options.Value.Collection("ContactMessages"));
    private IMongoCollection<NewsletterSubscriber> Subscribers=>db.Collection<NewsletterSubscriber>(options.Value.Collection("NewsletterSubscribers")).WithWriteConcern(WriteConcern.W1.With(journal:true));
    private DateTime Now=>clock.GetUtcNow().UtcDateTime;
    private string Link(string action,string id,string token)
    {
        var root=new Uri(options.Value.PublicBaseUrl);if(root.Scheme!="https"&&!(root.Scheme=="http"&&root.IsLoopback))throw new DomainException("InvalidPublicUrl");
        return new Uri(root,"/Pages/"+action+"?id="+Uri.EscapeDataString(id)+"&token="+Uri.EscapeDataString(token)).AbsoluteUri;
    }
    public async Task SubmitContactAsync(ContactDto dto,string? owner)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();if(owner!=null)MemberSecurity.Id(owner);
        await Contacts.InsertOneAsync(new ContactMessage{Id=ObjectId.GenerateNewId().ToString(),AppUserId=owner,Name=dto.Name.Trim(),Email=MemberSecurity.Email(dto.Email),Subject=dto.Subject.Trim(),Message=dto.Message.Trim(),CreatedUtc=Now,Version=1});
    }
    public async Task ReplyAsync(ContactReplyDto dto)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();var contact=await Contacts.Find(x=>x.Id==dto.Id).FirstOrDefaultAsync()??throw new DomainException("NotFound");
        if(contact.Version!=dto.Version)throw new DomainException("ConcurrentChange");
        var revision=contact.Version;
        if(contact.Status!="ReplyPreparing"||contact.Reply!=dto.Reply)
        {
            if((await Contacts.UpdateOneAsync(x=>x.Id==dto.Id&&x.Version==dto.Version,Builders<ContactMessage>.Update.Set(x=>x.Reply,dto.Reply).Set(x=>x.Status,"ReplyPreparing").Inc(x=>x.Version,1))).MatchedCount==0)throw new DomainException("ConcurrentChange");
            revision++;
        }
        await email.QueueAsync(new EmailEnvelope(contact.Email,"contact-reply",new Uri(new Uri(options.Value.PublicBaseUrl),"/Pages/Contact").AbsoluteUri,"tr-TR",Now.AddDays(7),dto.Reply,"contact:"+dto.Id+":"+revision));
        await Contacts.UpdateOneAsync(x=>x.Id==dto.Id&&x.Version==revision&&x.Status=="ReplyPreparing",Builders<ContactMessage>.Update.Set(x=>x.Status,"ReplyQueued"));
    }
    public async Task SetContactStatusAsync(string id,string status,long version)
    {
        db.EnsureWritable();MemberSecurity.Id(id);if(status is not ("Unread" or "Reviewed" or "Archived"))throw new DomainException("InvalidStatus");
        if((await Contacts.UpdateOneAsync(x=>x.Id==id&&x.Version==version,Builders<ContactMessage>.Update.Set(x=>x.Status,status).Inc(x=>x.Version,1))).MatchedCount==0)throw new DomainException("ConcurrentChange");
    }
    public async Task SubscribeAsync(NewsletterDto dto,string culture)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();if(!dto.Consent)throw new DomainException("ConsentRequired");
        var address=MemberSecurity.Email(dto.Email);var id=MemberSecurity.Hash(address);var existing=await Subscribers.Find(x=>x.Id==id).FirstOrDefaultAsync();
        if(existing?.Status=="Active"||existing?.LastRequestUtc>Now.AddSeconds(-options.Value.TokenRequestCooldownSeconds))return;
        var raw=MemberSecurity.NewToken();var expires=Now.AddMinutes(options.Value.VerificationMinutes);
        if(existing==null)
        {
            try{await Subscribers.InsertOneAsync(new NewsletterSubscriber{Id=id,Email=address,Culture=culture,Status="Pending",ConfirmHash=MemberSecurity.Hash(raw),ExpiresUtc=expires,LastRequestUtc=Now,CreatedUtc=Now});}
            catch(MongoWriteException ex)when(ex.WriteError.Category==ServerErrorCategory.DuplicateKey){return;}
        }
        else if((await Subscribers.UpdateOneAsync(x=>x.Id==id&&x.Status!="Active"&&x.LastRequestUtc==existing.LastRequestUtc,Builders<NewsletterSubscriber>.Update.Set(x=>x.Status,"Pending").Set(x=>x.ConfirmHash,MemberSecurity.Hash(raw)).Set(x=>x.ExpiresUtc,expires).Set(x=>x.LastRequestUtc,Now).Set(x=>x.UnsubscribeHash,null))).ModifiedCount==0)return;
        await email.QueueAsync(new EmailEnvelope(address,"newsletter-confirm",Link("ConfirmNewsletter",id,raw),culture,expires));
    }
    public async Task ConfirmNewsletterAsync(NewsletterTokenDto dto)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();var raw=MemberSecurity.NewToken();var expires=Now.AddDays(30);
        var subscriber=await Subscribers.FindOneAndUpdateAsync(x=>x.Id==dto.Id&&x.Status=="Pending"&&x.ConfirmHash==MemberSecurity.Hash(dto.Token)&&x.ExpiresUtc>Now,
            Builders<NewsletterSubscriber>.Update.Set(x=>x.Status,"Active").Set(x=>x.ConfirmHash,null).Set(x=>x.UnsubscribeHash,MemberSecurity.Hash(raw)).Set(x=>x.UnsubscribeExpiresUtc,expires));
        if(subscriber==null)throw new DomainException("InvalidToken");
        await email.QueueAsync(new EmailEnvelope(subscriber.Email,"newsletter-unsubscribe",Link("Unsubscribe",dto.Id,raw),subscriber.Culture,expires));
    }
    public async Task UnsubscribeAsync(NewsletterTokenDto dto)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();
        if((await Subscribers.UpdateOneAsync(x=>x.Id==dto.Id&&x.Status=="Active"&&x.UnsubscribeHash==MemberSecurity.Hash(dto.Token)&&x.UnsubscribeExpiresUtc>Now,
            Builders<NewsletterSubscriber>.Update.Set(x=>x.Status,"Unsubscribed").Set(x=>x.UnsubscribeHash,null).Set(x=>x.ConfirmHash,null))).ModifiedCount!=1)throw new DomainException("InvalidToken");
    }
    public async Task RequestUnsubscribeAsync(string address)
    {
        address=MemberSecurity.Email(address);db.EnsureWritable();var id=MemberSecurity.Hash(address);var raw=MemberSecurity.NewToken();var expiry=Now.AddMinutes(options.Value.ResetMinutes);
        var user=await Subscribers.FindOneAndUpdateAsync(x=>x.Id==id&&x.Status=="Active"&&x.LastRequestUtc<=Now.AddSeconds(-options.Value.TokenRequestCooldownSeconds),Builders<NewsletterSubscriber>.Update.Set(x=>x.UnsubscribeHash,MemberSecurity.Hash(raw)).Set(x=>x.UnsubscribeExpiresUtc,expiry).Set(x=>x.LastRequestUtc,Now));
        if(user!=null)await email.QueueAsync(new EmailEnvelope(user.Email,"newsletter-unsubscribe",Link("Unsubscribe",id,raw),user.Culture,expiry));
    }
    public async Task AdminUnsubscribeAsync(string id)
    {
        if(string.IsNullOrWhiteSpace(id)||id.Length!=64)throw new DomainException("InvalidForm");db.EnsureWritable();
        await Subscribers.UpdateOneAsync(x=>x.Id==id,Builders<NewsletterSubscriber>.Update.Set(x=>x.Status,"Unsubscribed").Set(x=>x.ConfirmHash,null).Set(x=>x.UnsubscribeHash,null));
    }
    public async Task<EngagementAdminDto> AdminListAsync(string module,int page=1,string? query=null)
    {
        if(page<1||page>10000||query?.Length>120)throw new DomainException("InvalidForm");
        var result=new EngagementAdminDto{Module=module,Page=page};
        if(module=="contact")
        {
            var f=Builders<ContactMessage>.Filter.Empty;if(!string.IsNullOrWhiteSpace(query))f=Builders<ContactMessage>.Filter.Regex(x=>x.Subject,new BsonRegularExpression(System.Text.RegularExpressions.Regex.Escape(query),"i"));
            var rows=await Contacts.Find(f).SortByDescending(x=>x.CreatedUtc).Skip((page-1)*30).Limit(31).ToListAsync();result.Contacts=rows.Take(30).ToList();result.HasNext=rows.Count>30;
        }
        else if(module=="newsletter")
        {
            var rows=await Subscribers.Find(FilterDefinition<NewsletterSubscriber>.Empty).SortByDescending(x=>x.CreatedUtc).Skip((page-1)*30).Limit(31).Project(x=>new NewsletterSubscriberDto(x.Id,x.Email,x.Status,x.CreatedUtc)).ToListAsync();result.Subscribers=rows.Take(30).ToList();result.HasNext=rows.Count>30;
        }
        else if(module=="activity")
        {
            var f=Builders<ActivityLog>.Filter.Empty;if(!string.IsNullOrWhiteSpace(query))f=Builders<ActivityLog>.Filter.Regex(x=>x.Action,new BsonRegularExpression(System.Text.RegularExpressions.Regex.Escape(query),"i"));
            var rows=await db.Collection<ActivityLog>(db.Settings.ActivityLogCollectionName).Find(f).SortByDescending(x=>x.AtUtc).Skip((page-1)*50).Limit(51).ToListAsync();result.Activities=rows.Take(50).ToList();result.HasNext=rows.Count>50;
            var ids=result.Activities.Select(x=>x.ActorId).Where(x=>ObjectId.TryParse(x,out _)).Distinct().ToArray();
            var users=await db.Collection<AppUser>(db.Settings.AppUserCollectionName).Find(Builders<AppUser>.Filter.In(x=>x.AppUserId,ids)).Project(x=>new{x.AppUserId,x.Name,x.Surname}).ToListAsync();result.Actors=users.ToDictionary(x=>x.AppUserId,x=>x.Name+" "+x.Surname);
        }
        else if(module=="notifications")
        {
            var rows=await db.Collection<Notification>(options.Value.Collection("Notifications")).Find(FilterDefinition<Notification>.Empty).SortByDescending(x=>x.CreatedUtc).Skip((page-1)*30).Limit(31).ToListAsync();result.Notifications=rows.Take(30).ToList();result.HasNext=rows.Count>30;
            result.Recipients=await db.Collection<AppUser>(db.Settings.AppUserCollectionName).Find(x=>x.IsActive).Project(x=>new RecipientDto(x.AppUserId,x.Name+" "+x.Surname)).ToListAsync();result.Actors=result.Recipients.ToDictionary(x=>x.Id,x=>x.Name);
        }
        else if(module=="outbox")
        {
            var rows=await db.Collection<EmailOutbox>(options.Value.Collection("EmailOutbox")).Find(FilterDefinition<EmailOutbox>.Empty).SortByDescending(x=>x.CreatedUtc).Skip((page-1)*30).Limit(31).Project(x=>new OutboxMetadataDto(x.EmailOutboxId,x.Purpose,x.Status,x.CreatedUtc,x.ExpiresUtc)).ToListAsync();result.Outbox=rows.Take(30).ToList();result.HasNext=rows.Count>30;
        }
        else throw new DomainException("NotFound");
        return result;
    }
}

