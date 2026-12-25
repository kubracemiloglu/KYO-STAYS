using Stayholm.Dtos.EngagementDtos;
namespace Stayholm.Services.Abstract;
public interface IEngagementService
{
    Task SubmitContactAsync(ContactDto dto,string? owner);
    Task ReplyAsync(ContactReplyDto dto);
    Task SetContactStatusAsync(string id,string status,long version);
    Task SubscribeAsync(NewsletterDto dto,string culture);
    Task ConfirmNewsletterAsync(NewsletterTokenDto dto);
    Task UnsubscribeAsync(NewsletterTokenDto dto);
    Task RequestUnsubscribeAsync(string email);
    Task AdminUnsubscribeAsync(string id);
    Task<EngagementAdminDto> AdminListAsync(string module,int page=1,string? query=null);
}

