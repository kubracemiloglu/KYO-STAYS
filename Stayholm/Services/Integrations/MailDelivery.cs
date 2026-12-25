using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.MemberDtos;
using Stayholm.Infrastructure;
using Stayholm.Settings;
using System.Text.Json;
namespace Stayholm.Services.Integrations;
public interface ITransport {Task Send(EmailEnvelope mail,CancellationToken ct);}
public sealed class SmtpTransport(IConfiguration config):ITransport
{
    public async Task Send(EmailEnvelope mail,CancellationToken ct){
        var msg=new MimeMessage();
        msg.From.Add(MailboxAddress.Parse(config["Smtp:From"]!));
        msg.To.Add(MailboxAddress.Parse(mail.Recipient));
        var action=mail.Purpose switch{"reset"=>new[]{"Parola sıfırlama","Reset password","パスワード再設定"},"booking"=>new[]{"Rezervasyon güncellemesi","Booking update","予約更新"},"contact-reply"=>new[]{"Yanıt","Reply","返信"},"newsletter-unsubscribe"=>new[]{"Aboneliği sonlandır","Unsubscribe","配信停止"},_=>new[]{"E-posta doğrulama","Verify email","メール認証"}};
        msg.Subject="KYO STAYS · "+action[mail.Culture.StartsWith("tr")?0:mail.Culture.StartsWith("ja")?2:1];
        msg.Body=new TextPart("plain"){Text=msg.Subject+"\n\n"+mail.Body+"\n\n"+mail.Link};
        using var smtp=new SmtpClient{Timeout=12000};
        int port=config.GetValue("Smtp:Port",587);
        await smtp.ConnectAsync(config["Smtp:Host"]!,port,port==465?SecureSocketOptions.SslOnConnect:SecureSocketOptions.StartTls,ct);
        await smtp.AuthenticateAsync(config["Smtp:User"]!,config["Smtp:Password"]!,ct);
        await smtp.SendAsync(msg,ct);
    }
}
public class Delivery(MongoContext db,IOptions<PhaseTwoOptions> options,IDataProtectionProvider provider,ITransport transport)
{
    public async Task<bool> Once(CancellationToken ct){
        db.EnsureWritable();
        var rows=db.Collection<EmailOutbox>(options.Value.Collection("EmailOutbox"));
        var now=DateTime.UtcNow;
        var claimed=await rows.FindOneAndUpdateAsync(x=>x.Status=="AwaitingTransport"&&x.ExpiresUtc>now,Builders<EmailOutbox>.Update.Set(x=>x.Status,"Sending"),new FindOneAndUpdateOptions<EmailOutbox>{Sort=Builders<EmailOutbox>.Sort.Ascending(x=>x.CreatedUtc)},ct);
        if(claimed==null)return false;
        string status="DeliveryReview";
        try{
            var mail=JsonSerializer.Deserialize<EmailEnvelope>(provider.CreateProtector("Stayholm.EmailOutbox.v1").Unprotect(claimed.ProtectedPayload))!;
            using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);deadline.CancelAfter(TimeSpan.FromSeconds(20));
            if(mail.ExpiresUtc>DateTime.UtcNow){
                await transport.Send(mail,deadline.Token);
                status="SmtpAccepted";
            }
        }catch(Exception){ /* A timeout after DATA is ambiguous. Do not resend blindly. */ }
        await rows.UpdateOneAsync(x=>x.EmailOutboxId==claimed.EmailOutboxId&&x.Status=="Sending",Builders<EmailOutbox>.Update.Set(x=>x.Status,status),cancellationToken:CancellationToken.None);
        return true;
    }
}
public sealed class OutboxWorker(IServiceScopeFactory scopes,IConfiguration config,ILogger<OutboxWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct){
        if(config["DatabaseSettingsKey:DatabaseName"]=="StayholmTestDb"||!config.GetValue<bool>("Smtp:Enabled")||new[]{"Host","User","Password","From"}.Any(k=>string.IsNullOrWhiteSpace(config["Smtp:"+k])))return;
        while(!ct.IsCancellationRequested){
            try{
                using var scope=scopes.CreateScope();
                if(await scope.ServiceProvider.GetRequiredService<Delivery>().Once(ct))continue;
            }catch(Exception){logger.LogWarning("Outbox unavailable");}
            await Task.Delay(10000,ct);
        }
    }
}
