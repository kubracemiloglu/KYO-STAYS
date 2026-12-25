using Stayholm.Dtos.MemberDtos;
namespace Stayholm.Services.Abstract;
public interface IMembershipService
{
    Task RegisterAsync(RegisterDto dto,string culture);
    Task RequestTokenAsync(string email,string purpose,string culture);
    Task ConfirmAsync(TokenDto dto,string purpose);
    Task ResetPasswordAsync(ResetPasswordDto dto);
    Task ChangePasswordAsync(string owner,PasswordChangeDto dto);
    Task RequestEmailChangeAsync(string owner,EmailChangeDto dto,string culture);
    Task RevokeSessionsAsync(string owner);
    Task<ProfileDto> ProfileAsync(string owner);
    Task SaveProfileAsync(string owner,ProfileDto dto);
    Task<PreferencesDto> PreferencesAsync(string owner);
    Task SavePreferencesAsync(string owner,PreferencesDto dto);
}
public interface IEmailService
{
    Task<EmailQueueResult> QueueAsync(EmailEnvelope message);
}

