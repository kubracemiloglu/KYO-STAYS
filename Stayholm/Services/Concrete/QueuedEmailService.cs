using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.MemberDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using Stayholm.Settings;
using System.Text.Json;
namespace Stayholm.Services.Concrete;
public sealed class QueuedEmailService(MongoContext db,IOptions<PhaseTwoOptions> options,IDataProtectionProvider protection) : IEmailService
{
    public async Task<EmailQueueResult> QueueAsync(EmailEnvelope message)
    {
        db.EnsureWritable();
        var encrypted=protection.CreateProtector("Stayholm.EmailOutbox.v1").Protect(JsonSerializer.Serialize(message));
        await db.Collection<EmailOutbox>(options.Value.Collection("EmailOutbox")).Indexes.CreateOneAsync(new CreateIndexModel<EmailOutbox>(Builders<EmailOutbox>.IndexKeys.Ascending(x=>x.ExpiresUtc),new CreateIndexOptions{ExpireAfter=TimeSpan.Zero,Name="OutboxExpiry_ttl"}));
        var id=message.DeduplicationKey==null?ObjectId.GenerateNewId().ToString():MemberSecurity.Hash(message.Purpose+":"+message.DeduplicationKey);
        try{await db.Collection<EmailOutbox>(options.Value.Collection("EmailOutbox")).UpdateOneAsync(x=>x.EmailOutboxId==id,Builders<EmailOutbox>.Update.SetOnInsert(x=>x.Purpose,message.Purpose).SetOnInsert(x=>x.ProtectedPayload,encrypted).SetOnInsert(x=>x.Status,"AwaitingTransport").SetOnInsert(x=>x.CreatedUtc,DateTime.UtcNow).SetOnInsert(x=>x.ExpiresUtc,message.ExpiresUtc),new UpdateOptions{IsUpsert=true});}
        catch(MongoWriteException ex)when(ex.WriteError.Category==ServerErrorCategory.DuplicateKey){}
        return new EmailQueueResult("AwaitingTransport");
    }
}

