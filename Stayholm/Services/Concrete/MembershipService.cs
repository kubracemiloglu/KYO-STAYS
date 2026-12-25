using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.MemberDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using Stayholm.Settings;
namespace Stayholm.Services.Concrete;
public sealed class MembershipService(MongoContext db,IOptions<PhaseTwoOptions> options,IPasswordHasher<AppUser> hasher,IEmailService email,TimeProvider clock,ILogger<MembershipService>? logger=null) : IMembershipService
{
    private IMongoCollection<AppUser> Users=>db.Collection<AppUser>(db.Settings.AppUserCollectionName).WithWriteConcern(WriteConcern.W1.With(journal:true));
    private DateTime Now=>clock.GetUtcNow().UtcDateTime;
    private async Task Audit(string action,string owner)
    {
        try{await db.Collection<ActivityLog>(db.Settings.ActivityLogCollectionName).InsertOneAsync(new ActivityLog{Action=action,ActorId=owner,AtUtc=Now});}
        catch(MongoException ex){logger?.LogWarning("Security audit write failed: {FailureType}",ex.GetType().Name);}
    }
    internal static FilterDefinition<AppUser> StampFilter(AppUser user)=>user.SecurityStamp==""?
        Builders<AppUser>.Filter.Eq(x=>x.SecurityStamp,"")|Builders<AppUser>.Filter.Exists("SecurityStamp",false):Builders<AppUser>.Filter.Eq(x=>x.SecurityStamp,user.SecurityStamp);
    private async Task<AppUser> Owner(string id)
    {
        MemberSecurity.Id(id);return await Users.Find(x=>x.AppUserId==id&&x.IsActive).FirstOrDefaultAsync()??throw new DomainException("AccessDenied");
    }
    private async Task<AppUser> TokenOwner(string id)=>await Users.Find(x=>x.AppUserId==id&&x.IsActive).FirstOrDefaultAsync()??throw new DomainException("InvalidToken");
    private string Link(string action,string id,string token)
    {
        var root=new Uri(options.Value.PublicBaseUrl);
        if(root.Scheme!="https" && !(root.Scheme=="http"&&root.IsLoopback))throw new DomainException("InvalidPublicUrl");
        return new Uri(root,"/Account/"+action+"?userId="+Uri.EscapeDataString(id)+"&token="+Uri.EscapeDataString(token)).AbsoluteUri;
    }
    private Task Queue(AppUser user,string purpose,string raw,DateTime expires,string culture,string? recipient=null)=>
        email.QueueAsync(new EmailEnvelope(recipient??user.Email,purpose,Link(purpose=="reset"?"ResetPassword":purpose=="emailchange"?"ConfirmEmailChange":"ConfirmEmail",user.AppUserId,raw),culture,expires));
    public async Task RegisterAsync(RegisterDto dto,string culture)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();
        var address=MemberSecurity.Email(dto.Email);
        await Users.Indexes.CreateOneAsync(new CreateIndexModel<AppUser>(Builders<AppUser>.IndexKeys.Ascending(x=>x.Email),new CreateIndexOptions{Unique=true,Name="Email_unique"}));
        if(await Users.Find(x=>x.Email==address).AnyAsync())return; // Do not enumerate accounts.
        var raw=MemberSecurity.NewToken();
        var user=new AppUser{AppUserId=ObjectId.GenerateNewId().ToString(),Name=dto.Name.Trim(),Surname=dto.Surname.Trim(),Email=address,PasswordHash="",Role="Customer",IsActive=true,
            CreatedDate=Now,SecurityStamp=MemberSecurity.Stamp(),RequiresEmailConfirmation=true,IsEmailConfirmed=false,Preferences=new MemberPreferences{Culture=culture is "tr-TR" or "en-US" or "ja-JP"?culture:"tr-TR"},LastTokenRequestUtc=Now};
        user.PasswordHash=hasher.HashPassword(user,dto.Password);
        user.VerificationToken=new AccountToken{Hash=MemberSecurity.Hash(raw),Stamp=user.SecurityStamp,ExpiresUtc=Now.AddMinutes(options.Value.VerificationMinutes)};
        try{await Users.InsertOneAsync(user);}catch(MongoWriteException ex)when(ex.WriteError.Category==ServerErrorCategory.DuplicateKey){return;}
        await Audit("Security.Registered",user.AppUserId);
        await Queue(user,"verify",raw,user.VerificationToken.ExpiresUtc,user.Preferences.Culture);
    }
    public async Task RequestTokenAsync(string address,string purpose,string culture)
    {
        db.EnsureWritable();address=MemberSecurity.Email(address);
        if(purpose is not ("verify" or "reset"))throw new DomainException("InvalidForm");
        var user=await Users.Find(x=>x.Email==address&&x.IsActive).FirstOrDefaultAsync();
        if(user==null || purpose=="verify"&&user.IsEmailConfirmed)return;
        var raw=MemberSecurity.NewToken();var token=new AccountToken{Hash=MemberSecurity.Hash(raw),Stamp=user.SecurityStamp,ExpiresUtc=Now.AddMinutes(purpose=="reset"?options.Value.ResetMinutes:options.Value.VerificationMinutes)};
        var b=Builders<AppUser>.Filter;
        var filter=b.Eq(x=>x.AppUserId,user.AppUserId)&StampFilter(user)&b.Eq(x=>x.IsActive,true)&
            (b.Eq(x=>x.LastTokenRequestUtc,null)|b.Lte(x=>x.LastTokenRequestUtc,Now.AddSeconds(-options.Value.TokenRequestCooldownSeconds)));
        var update=Builders<AppUser>.Update.Set(x=>x.LastTokenRequestUtc,Now);
        update=purpose=="reset"?update.Set(x=>x.ResetToken,token):update.Set(x=>x.VerificationToken,token);
        if((await Users.UpdateOneAsync(filter,update)).ModifiedCount==0)return;
        await Queue(user,purpose,raw,token.ExpiresUtc,culture);
    }
    public async Task ConfirmAsync(TokenDto dto,string purpose)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();
        if(purpose is not ("verify" or "emailchange"))throw new DomainException("InvalidToken");
        var user=await TokenOwner(dto.UserId);
        var b=Builders<AppUser>.Filter;
        var filter=b.Eq(x=>x.AppUserId,user.AppUserId)&b.Eq(x=>x.IsActive,true)&StampFilter(user);
        UpdateDefinition<AppUser> update;
        if(purpose=="verify")
        {
            filter &= b.Eq(x=>x.VerificationToken!.Hash,MemberSecurity.Hash(dto.Token))&b.Gt(x=>x.VerificationToken!.ExpiresUtc,Now)&b.Eq(x=>x.VerificationToken!.Stamp,user.SecurityStamp);
            update=Builders<AppUser>.Update.Set(x=>x.IsEmailConfirmed,true).Set(x=>x.VerificationToken,(AccountToken?)null);
        }
        else
        {
            if(string.IsNullOrEmpty(user.PendingEmail))throw new DomainException("InvalidToken");
            filter &= b.Eq(x=>x.EmailChangeToken!.Hash,MemberSecurity.Hash(dto.Token))&b.Gt(x=>x.EmailChangeToken!.ExpiresUtc,Now)&b.Eq(x=>x.EmailChangeToken!.Stamp,user.SecurityStamp);
            update=Builders<AppUser>.Update.Set(x=>x.Email,user.PendingEmail).Set(x=>x.PendingEmail,null).Set(x=>x.IsEmailConfirmed,true).Set(x=>x.EmailChangeToken,(AccountToken?)null)
                .Set(x=>x.SecurityStamp,MemberSecurity.Stamp()).Set(x=>x.ResetToken,(AccountToken?)null).Set(x=>x.VerificationToken,(AccountToken?)null);
        }
        if((await Users.UpdateOneAsync(filter,update)).ModifiedCount!=1)throw new DomainException("InvalidToken");
        await Audit(purpose=="verify"?"Security.EmailVerified":"Security.EmailChanged",user.AppUserId);
    }
    public async Task ResetPasswordAsync(ResetPasswordDto dto)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();var user=await TokenOwner(dto.UserId);
        var b=Builders<AppUser>.Filter;var filter=b.Eq(x=>x.AppUserId,user.AppUserId)&b.Eq(x=>x.IsActive,true)&StampFilter(user)&b.Eq(x=>x.ResetToken!.Hash,MemberSecurity.Hash(dto.Token))&
            b.Gt(x=>x.ResetToken!.ExpiresUtc,Now)&b.Eq(x=>x.ResetToken!.Stamp,user.SecurityStamp);
        var update=Builders<AppUser>.Update.Set(x=>x.PasswordHash,hasher.HashPassword(user,dto.Password)).Set(x=>x.SecurityStamp,MemberSecurity.Stamp()).Set(x=>x.ResetToken,(AccountToken?)null)
            .Set(x=>x.EmailChangeToken,(AccountToken?)null).Set(x=>x.VerificationToken,(AccountToken?)null).Set(x=>x.PendingEmail,null).Set(x=>x.FailedLoginCount,0).Set(x=>x.LockoutEndUtc,null);
        if((await Users.UpdateOneAsync(filter,update)).ModifiedCount!=1)throw new DomainException("InvalidToken");
        await Audit("Security.PasswordReset",user.AppUserId);
    }
    private void VerifyPassword(AppUser user,string current)
    {
        if(user.LockoutEndUtc>Now)throw new DomainException("InvalidLogin");
        PasswordVerificationResult result;try{result=hasher.VerifyHashedPassword(user,user.PasswordHash,current);}catch(FormatException){throw new DomainException("InvalidLogin");}
        if(result==PasswordVerificationResult.Failed)throw new DomainException("InvalidLogin");
    }
    public async Task ChangePasswordAsync(string owner,PasswordChangeDto dto)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();var user=await Owner(owner);VerifyPassword(user,dto.CurrentPassword);
        var filter=Builders<AppUser>.Filter.Eq(x=>x.AppUserId,owner)&StampFilter(user)&Builders<AppUser>.Filter.Eq(x=>x.PasswordHash,user.PasswordHash);
        var update=Builders<AppUser>.Update.Set(x=>x.PasswordHash,hasher.HashPassword(user,dto.Password)).Set(x=>x.SecurityStamp,MemberSecurity.Stamp()).Set(x=>x.ResetToken,(AccountToken?)null)
            .Set(x=>x.VerificationToken,(AccountToken?)null).Set(x=>x.EmailChangeToken,(AccountToken?)null).Set(x=>x.PendingEmail,null).Set(x=>x.FailedLoginCount,0).Set(x=>x.LockoutEndUtc,null);
        if((await Users.UpdateOneAsync(filter,update)).ModifiedCount!=1)throw new DomainException("ConcurrentChange");
        await Audit("Security.PasswordChanged",owner);
    }
    public async Task RequestEmailChangeAsync(string owner,EmailChangeDto dto,string culture)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();var user=await Owner(owner);VerifyPassword(user,dto.CurrentPassword);
        var address=MemberSecurity.Email(dto.Email);if(address==user.Email)throw new DomainException("InvalidForm");
        if(await Users.Find(x=>x.Email==address).AnyAsync())throw new DomainException("EmailInUse");
        var raw=MemberSecurity.NewToken();var token=new AccountToken{Hash=MemberSecurity.Hash(raw),Stamp=user.SecurityStamp,ExpiresUtc=Now.AddMinutes(options.Value.VerificationMinutes)};
        var filter=Builders<AppUser>.Filter.Eq(x=>x.AppUserId,owner)&StampFilter(user)&(Builders<AppUser>.Filter.Eq(x=>x.LastTokenRequestUtc,null)|Builders<AppUser>.Filter.Lte(x=>x.LastTokenRequestUtc,Now.AddSeconds(-options.Value.TokenRequestCooldownSeconds)));
        if((await Users.UpdateOneAsync(filter,Builders<AppUser>.Update.Set(x=>x.PendingEmail,address).Set(x=>x.EmailChangeToken,token).Set(x=>x.LastTokenRequestUtc,Now))).ModifiedCount!=1)throw new DomainException("TokenCooldown");
        await Queue(user,"emailchange",raw,token.ExpiresUtc,culture,address);
    }
    public async Task RevokeSessionsAsync(string owner)
    {
        db.EnsureWritable();await Owner(owner);
        await Users.UpdateOneAsync(x=>x.AppUserId==owner&&x.IsActive,Builders<AppUser>.Update.Set(x=>x.SecurityStamp,MemberSecurity.Stamp()).Set(x=>x.ResetToken,(AccountToken?)null).Set(x=>x.VerificationToken,(AccountToken?)null).Set(x=>x.EmailChangeToken,(AccountToken?)null).Set(x=>x.PendingEmail,null));
        await Audit("Security.SessionsRevoked",owner);
    }
    public async Task<ProfileDto> ProfileAsync(string owner)
    {
        var user=await Owner(owner);return new ProfileDto{Name=user.Name,Surname=user.Surname,Email=user.Email,IsEmailConfirmed=user.IsEmailConfirmed,PhoneNumber=user.PhoneNumber,Country=user.Country,City=user.City,ProfileImageUrl=user.ProfileImageUrl};
    }
    public async Task SaveProfileAsync(string owner,ProfileDto dto)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();await Owner(owner);if(!SafeImage.IsAllowed(dto.ProfileImageUrl))throw new DomainException("InvalidImage");
        await Users.UpdateOneAsync(x=>x.AppUserId==owner&&x.IsActive,Builders<AppUser>.Update.Set(x=>x.Name,dto.Name.Trim()).Set(x=>x.Surname,dto.Surname.Trim()).Set(x=>x.PhoneNumber,dto.PhoneNumber).Set(x=>x.Country,dto.Country).Set(x=>x.City,dto.City).Set(x=>x.ProfileImageUrl,dto.ProfileImageUrl));
    }
    public async Task<PreferencesDto> PreferencesAsync(string owner)
    {
        var prefs=(await Owner(owner)).Preferences??new MemberPreferences();return new PreferencesDto{Culture=prefs.Culture,DisplayCurrency=prefs.DisplayCurrency,EmailNotifications=prefs.EmailNotifications,MarketingConsent=prefs.MarketingConsent};
    }
    public async Task SavePreferencesAsync(string owner,PreferencesDto dto)
    {
        MemberSecurity.Validate(dto);db.EnsureWritable();await Owner(owner);
        await Users.UpdateOneAsync(x=>x.AppUserId==owner&&x.IsActive,Builders<AppUser>.Update.Set(x=>x.Preferences,new MemberPreferences{Culture=dto.Culture,DisplayCurrency=dto.DisplayCurrency,EmailNotifications=dto.EmailNotifications,MarketingConsent=dto.MarketingConsent}));
    }
}

