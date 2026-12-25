using Microsoft.AspNetCore.Identity;
using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Infrastructure;
using Stayholm.Models;
using Stayholm.Services.Abstract;
namespace Stayholm.Services.Concrete;
public sealed class AccountService(MongoContext db,IPasswordHasher<AppUser> hasher) : IAccountService
{
    private IMongoCollection<AppUser> Users=>db.Collection<AppUser>(db.Settings.AppUserCollectionName).WithWriteConcern(WriteConcern.W1.With(journal:true));
    public async Task<AppUser?> AuthenticateAsync(string email,string password)
    {
        var user=await Users.Find(x=>x.Email==email.Trim().ToLowerInvariant() && x.IsActive).FirstOrDefaultAsync();
        // Work even on failed lookup to reduce account enumeration by password hashing time.
        var dummy=new AppUser();
        var hash=user?.PasswordHash??hasher.HashPassword(dummy,"unavailable-account");
        PasswordVerificationResult result;
        try{result=hasher.VerifyHashedPassword(user??dummy,hash,password);}catch(FormatException){return null;}
        if(user==null)return null;
        if(result==PasswordVerificationResult.Failed)
        {
            var attempts=await Users.FindOneAndUpdateAsync(x=>x.AppUserId==user.AppUserId&&x.PasswordHash==user.PasswordHash,Builders<AppUser>.Update.Inc(x=>x.FailedLoginCount,1),new FindOneAndUpdateOptions<AppUser>{ReturnDocument=ReturnDocument.After});
            if(attempts?.FailedLoginCount>=5)await Users.UpdateOneAsync(x=>x.AppUserId==user.AppUserId&&x.FailedLoginCount>=5,Builders<AppUser>.Update.Set(x=>x.LockoutEndUtc,DateTime.UtcNow.AddMinutes(15)));
            return null;
        }
        if(user.LockoutEndUtc>DateTime.UtcNow || user.RequiresEmailConfirmation&&!user.IsEmailConfirmed)return null;
        db.EnsureWritable();
        var update=Builders<AppUser>.Update.Set(x=>x.LastLoginDate,DateTime.UtcNow).Set(x=>x.FailedLoginCount,0).Set(x=>x.LockoutEndUtc,null);
        if(result==PasswordVerificationResult.SuccessRehashNeeded)update=update.Set(x=>x.PasswordHash,hasher.HashPassword(user,password));
        if((await Users.UpdateOneAsync(x=>x.AppUserId==user.AppUserId&&x.IsActive&&x.PasswordHash==user.PasswordHash&&x.LockoutEndUtc<=DateTime.UtcNow,update)).MatchedCount==0)
        {
            var legacy=Builders<AppUser>.Filter.Eq(x=>x.AppUserId,user.AppUserId)&Builders<AppUser>.Filter.Eq(x=>x.IsActive,true)&Builders<AppUser>.Filter.Eq(x=>x.PasswordHash,user.PasswordHash)&Builders<AppUser>.Filter.Eq(x=>x.LockoutEndUtc,null);
            if((await Users.UpdateOneAsync(legacy,update)).MatchedCount==0)return null;
        }
        return user;
    }
    public async Task<AppUser?> ValidateSessionAsync(string id)
    {
        if(!ObjectId.TryParse(id,out _))return null;
        return await Users.Find(x=>x.AppUserId==id && x.IsActive).Project(x=>new AppUser{AppUserId=x.AppUserId,Name=x.Name,Surname=x.Surname,Email=x.Email,Role=x.Role,IsActive=x.IsActive,SecurityStamp=x.SecurityStamp??"",RequiresEmailConfirmation=x.RequiresEmailConfirmation,IsEmailConfirmed=x.IsEmailConfirmed}).FirstOrDefaultAsync();
    }
    public async Task SaveAsync(UserEditModel model)
    {
        db.EnsureWritable();
        await Users.Indexes.CreateOneAsync(new CreateIndexModel<AppUser>(Builders<AppUser>.IndexKeys.Ascending(x=>x.Email),new CreateIndexOptions{Unique=true,Name="Email_unique"}));
        model.Email=model.Email.Trim().ToLowerInvariant();
        if(string.IsNullOrWhiteSpace(model.Name)||model.Name.Length>80||string.IsNullOrWhiteSpace(model.Surname)||model.Surname.Length>80||!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(model.Email)||model.Email.Length>254||model.Password?.Length>128)throw new DomainException("InvalidForm");
        if(await Users.Find(x=>x.Email==model.Email && x.AppUserId!=model.AppUserId).AnyAsync())throw new DomainException("EmailInUse");
        if(model.Role is not ("Admin" or "Customer"))throw new DomainException("InvalidRole");
        if(string.IsNullOrEmpty(model.AppUserId))
        {
            if(string.IsNullOrEmpty(model.Password)||model.Password.Length<12)throw new DomainException("PasswordTooShort");
            var user=new AppUser{AppUserId=ObjectId.GenerateNewId().ToString(),Name=model.Name.Trim(),Surname=model.Surname.Trim(),Email=model.Email,Role=model.Role,
                IsActive=model.IsActive,CreatedDate=DateTime.UtcNow,PasswordHash="",SecurityStamp=MemberSecurity.Stamp()};
            user.PasswordHash=hasher.HashPassword(user,model.Password); await Users.InsertOneAsync(user);
        }
        else
        {
            var existing=await Users.Find(x=>x.AppUserId==model.AppUserId).FirstOrDefaultAsync()??throw new DomainException("NotFound");
            if(existing.Role=="Admin" && existing.IsActive && (!model.IsActive || model.Role!="Admin"))throw new DomainException("AdminProtection");
            var update=Builders<AppUser>.Update.Set(x=>x.Name,model.Name.Trim()).Set(x=>x.Surname,model.Surname.Trim()).Set(x=>x.Email,model.Email).Set(x=>x.Role,model.Role).Set(x=>x.IsActive,model.IsActive);
            bool changePassword = !string.IsNullOrWhiteSpace(model.Password);
            if (changePassword)
            {
                if (model.Password!.Length < 12) throw new DomainException("PasswordTooShort");
                update = update.Set(x => x.PasswordHash, hasher.HashPassword(existing, model.Password));
            }
            if (existing.Email != model.Email) update = update.Set(x => x.IsEmailConfirmed, false);
            if (changePassword || existing.Email != model.Email || existing.Role != model.Role || existing.IsActive != model.IsActive)
                update = update.Set(x => x.SecurityStamp, MemberSecurity.Stamp()).Set(x => x.ResetToken, null)
                    .Set(x => x.VerificationToken, null).Set(x => x.EmailChangeToken, null).Set(x => x.PendingEmail, null);
            var current = Builders<AppUser>.Filter.Where(x => x.AppUserId == existing.AppUserId &&
                x.Role == existing.Role && x.IsActive == existing.IsActive && x.Email == existing.Email);
            var result = await Users.UpdateOneAsync(current & MembershipService.StampFilter(existing), update);
            if (result.MatchedCount == 0) throw new DomainException("InvalidForm");
        }
    }
}

