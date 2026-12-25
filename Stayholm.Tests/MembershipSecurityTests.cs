using Microsoft.AspNetCore.DataProtection;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.MemberDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Concrete;
using Xunit;
namespace Stayholm.Tests;
public sealed class MembershipSecurityTests : IAsyncLifetime
{
    private readonly string generatedPassword1 = PhaseTwoFixture.NewPassword();
    private readonly string generatedPassword2 = PhaseTwoFixture.NewPassword();
    private readonly string generatedPassword3 = PhaseTwoFixture.NewPassword();
    private readonly string generatedPassword4 = PhaseTwoFixture.NewPassword();
    private readonly PhaseTwoFixture f=new();
    public Task InitializeAsync()=>f.InitializeAsync();
    public Task DisposeAsync()=>f.DisposeAsync();
    [Theory]
    [InlineData("role")]
    [InlineData("email")]
    [InlineData("disable")]
    public async Task AdminSecurityEditRevokesOldTokensWithoutPasswordChange(string field)
    {
        var user = await f.Register();
        var token = new TokenDto { UserId = user.AppUserId, Token = PhaseTwoFixture.Raw(f.Email.Messages.Single()) };
        await f.Accounts.SaveAsync(new Stayholm.Models.UserEditModel {
            AppUserId = user.AppUserId, Name = user.Name, Surname = user.Surname,
            Email = field == "email" ? "changed@example.invalid" : user.Email,
            Role = field == "role" ? "Admin" : "Customer", IsActive = field != "disable"
        });
        var updated = await f.Db.Collection<AppUser>(f.Settings.Value.AppUserCollectionName)
            .Find(x => x.AppUserId == user.AppUserId).SingleAsync();
        Assert.NotEqual(user.SecurityStamp, updated.SecurityStamp);
        Assert.Null(updated.VerificationToken);
        Assert.Equal(user.PasswordHash, updated.PasswordHash);
        await Assert.ThrowsAsync<DomainException>(() => f.Membership.ConfirmAsync(token, "verify"));
    }
    [Fact]public async Task RegistrationIsCustomerUnconfirmedAndNeverStoresRawToken()
    {
        var user=await f.Register();var email=Assert.Single(f.Email.Messages);
        Assert.Equal("Customer",user.Role);Assert.False(user.IsEmailConfirmed);Assert.True(user.RequiresEmailConfirmation);
        Assert.NotEqual(PhaseTwoFixture.Password,user.PasswordHash);Assert.NotEqual(PhaseTwoFixture.Raw(email),user.VerificationToken!.Hash);
        Assert.Null(await f.Accounts.AuthenticateAsync(user.Email,PhaseTwoFixture.Password));
    }
    [Fact]public async Task VerificationIsAtomicSingleUse()
    {
        var user=await f.Register();var dto=new TokenDto{UserId=user.AppUserId,Token=PhaseTwoFixture.Raw(f.Email.Messages.Single())};
        var results=await Task.WhenAll(Enumerable.Range(0,12).Select(async _=>{try{await f.Membership.ConfirmAsync(dto,"verify");return true;}catch(DomainException){return false;}}));
        Assert.Equal(1,results.Count(x=>x));Assert.NotNull(await f.Accounts.AuthenticateAsync(user.Email,PhaseTwoFixture.Password));
    }
    [Fact]public async Task ExpiredVerificationCannotBeConsumed()
    {
        var user=await f.Register();var token=PhaseTwoFixture.Raw(f.Email.Messages.Single());f.Clock.Advance(TimeSpan.FromMinutes(61));
        await Assert.ThrowsAsync<DomainException>(()=>f.Membership.ConfirmAsync(new TokenDto{UserId=user.AppUserId,Token=token},"verify"));
    }
    [Fact]public async Task TokenForAnotherAccountOrPurposeIsRejected()
    {
        var user=await f.Register();var token=PhaseTwoFixture.Raw(f.Email.Messages.Single());
        await Assert.ThrowsAsync<DomainException>(()=>f.Membership.ConfirmAsync(new TokenDto{UserId=f.Owner,Token=token},"verify"));
        await Assert.ThrowsAsync<DomainException>(()=>f.Membership.ResetPasswordAsync(new ResetPasswordDto{UserId=user.AppUserId,Token=token,Password=generatedPassword1,ConfirmPassword=generatedPassword1}));
    }
    [Fact]public async Task UnknownAndDuplicateAccountsDoNotRevealOrSendExtraMessages()
    {
        await f.Membership.RequestTokenAsync("missing@example.invalid","reset","tr-TR");Assert.Empty(f.Email.Messages);
        await f.Register();await f.Register();Assert.Single(f.Email.Messages);
    }
    [Fact]public async Task ResendInvalidatesPreviousTokenAndEnforcesCooldown()
    {
        var user=await f.Register();var old=PhaseTwoFixture.Raw(f.Email.Messages.Single());
        await f.Membership.RequestTokenAsync(user.Email,"verify","en-US");Assert.Single(f.Email.Messages);
        f.Clock.Advance(TimeSpan.FromSeconds(61));await f.Membership.RequestTokenAsync(user.Email,"verify","en-US");
        Assert.Equal(2,f.Email.Messages.Count);await Assert.ThrowsAsync<DomainException>(()=>f.Membership.ConfirmAsync(new TokenDto{UserId=user.AppUserId,Token=old},"verify"));
        await f.Membership.ConfirmAsync(new TokenDto{UserId=user.AppUserId,Token=PhaseTwoFixture.Raw(f.Email.Messages.Last())},"verify");
    }
    [Fact]public async Task PasswordResetConsumesOnceAndRevokesStamp()
    {
        var user=await f.Db.Collection<AppUser>(f.Settings.Value.AppUserCollectionName).Find(x=>x.AppUserId==f.Owner).FirstAsync();
        await f.Membership.RequestTokenAsync(user.Email,"reset","en-US");var token=PhaseTwoFixture.Raw(f.Email.Messages.Single());
        var dto=new ResetPasswordDto{UserId=f.Owner,Token=token,Password=generatedPassword1,ConfirmPassword=generatedPassword1};
        var results=await Task.WhenAll(Enumerable.Range(0,12).Select(async _=>{try{await f.Membership.ResetPasswordAsync(dto);return true;}catch(DomainException){return false;}}));
        Assert.Equal(1,results.Count(x=>x));Assert.Null(await f.Accounts.AuthenticateAsync(user.Email,PhaseTwoFixture.Password));Assert.NotNull(await f.Accounts.AuthenticateAsync(user.Email,dto.Password));
        Assert.NotEqual(user.SecurityStamp,(await f.Accounts.ValidateSessionAsync(f.Owner))!.SecurityStamp);
    }
    [Fact]public async Task ResetExpiryIsEnforced()
    {
        var user=await f.Accounts.ValidateSessionAsync(f.Owner);await f.Membership.RequestTokenAsync(user!.Email,"reset","en-US");f.Clock.Advance(TimeSpan.FromMinutes(6));
        await Assert.ThrowsAsync<DomainException>(()=>f.Membership.ResetPasswordAsync(new ResetPasswordDto{UserId=f.Owner,Token=PhaseTwoFixture.Raw(f.Email.Messages.Single()),Password=generatedPassword1,ConfirmPassword=generatedPassword1}));
    }
    [Fact]public async Task PasswordChangeRequiresCurrentPasswordAndRevokesReset()
    {
        var user=await f.Accounts.ValidateSessionAsync(f.Owner);await f.Membership.RequestTokenAsync(user!.Email,"reset","en-US");var raw=PhaseTwoFixture.Raw(f.Email.Messages.Single());
        await Assert.ThrowsAsync<DomainException>(()=>f.Membership.ChangePasswordAsync(f.Owner,new PasswordChangeDto{CurrentPassword="wrong",Password=generatedPassword1,ConfirmPassword=generatedPassword1}));
        await f.Membership.ChangePasswordAsync(f.Owner,new PasswordChangeDto{CurrentPassword=PhaseTwoFixture.Password,Password=generatedPassword1,ConfirmPassword=generatedPassword1});
        await Assert.ThrowsAsync<DomainException>(()=>f.Membership.ResetPasswordAsync(new ResetPasswordDto{UserId=f.Owner,Token=raw,Password=generatedPassword2,ConfirmPassword=generatedPassword2}));
    }
    [Fact]public async Task EmailChangeIsConfirmedNotImmediateAndRevokesSessions()
    {
        var before=await f.Accounts.ValidateSessionAsync(f.Owner);
        await f.Membership.RequestEmailChangeAsync(f.Owner,new EmailChangeDto{Email="changed@example.invalid",CurrentPassword=PhaseTwoFixture.Password},"en-US");
        Assert.Equal(before!.Email,(await f.Accounts.ValidateSessionAsync(f.Owner))!.Email);
        var token=new TokenDto{UserId=f.Owner,Token=PhaseTwoFixture.Raw(f.Email.Messages.Single())};await f.Membership.ConfirmAsync(token,"emailchange");
        var after=await f.Accounts.ValidateSessionAsync(f.Owner);Assert.Equal("changed@example.invalid",after!.Email);Assert.NotEqual(before.SecurityStamp,after.SecurityStamp);
        await Assert.ThrowsAsync<DomainException>(()=>f.Membership.ConfirmAsync(token,"emailchange"));
    }
    [Fact]public async Task ConcurrentPasswordResetAndChangeHaveOneWinner()
    {
        var user=await f.Accounts.ValidateSessionAsync(f.Owner);await f.Membership.RequestTokenAsync(user!.Email,"reset","en-US");var token=PhaseTwoFixture.Raw(f.Email.Messages.Single());
        async Task<bool> Reset(){try{await f.Membership.ResetPasswordAsync(new ResetPasswordDto{UserId=f.Owner,Token=token,Password=generatedPassword3,ConfirmPassword=generatedPassword3});return true;}catch(DomainException){return false;}}
        async Task<bool> Change(){try{await f.Membership.ChangePasswordAsync(f.Owner,new PasswordChangeDto{CurrentPassword=PhaseTwoFixture.Password,Password=generatedPassword4,ConfirmPassword=generatedPassword4});return true;}catch(DomainException){return false;}}
        Assert.Equal(1,(await Task.WhenAll(Reset(),Change())).Count(x=>x));
    }
    [Fact]public async Task InactiveAccountCannotUseValidToken()
    {
        var user=await f.Register();await f.Db.Collection<AppUser>(f.Settings.Value.AppUserCollectionName).UpdateOneAsync(x=>x.AppUserId==user.AppUserId,Builders<AppUser>.Update.Set(x=>x.IsActive,false));
        await Assert.ThrowsAsync<DomainException>(()=>f.Membership.ConfirmAsync(new TokenDto{UserId=user.AppUserId,Token=PhaseTwoFixture.Raw(f.Email.Messages.Single())},"verify"));
    }
    [Fact]public async Task EmailQueueFailureNeverReportsSentAndResendRecovers()
    {
        f.Email.Fail=true;await Assert.ThrowsAsync<InvalidOperationException>(()=>f.Register());Assert.Empty(f.Email.Messages);
        f.Email.Fail=false;f.Clock.Advance(TimeSpan.FromSeconds(61));await f.Membership.RequestTokenAsync("new@example.invalid","verify","en-US");Assert.Single(f.Email.Messages);
    }
    [Fact]public async Task RealOutboxEncryptsSecretsAndIsIdempotent()
    {
        var provider=new EphemeralDataProtectionProvider();var service=new QueuedEmailService(f.Db,f.Options,provider);
        var raw=MemberSecurity.NewToken();var message=new EmailEnvelope("sensitive@example.invalid","reset","https://example.invalid/reset?token="+raw,"en-US",DateTime.UtcNow.AddMinutes(5),"","same-operation");
        var outcomes=await Task.WhenAll(Enumerable.Range(0,8).Select(_=>service.QueueAsync(message)));
        Assert.All(outcomes,x=>Assert.Equal("AwaitingTransport",x.Status));
        var stored=Assert.Single(await f.Collection<EmailOutbox>("EmailOutbox").Find(FilterDefinition<EmailOutbox>.Empty).ToListAsync());
        Assert.DoesNotContain(raw,stored.ProtectedPayload);Assert.DoesNotContain(message.Recipient,stored.ProtectedPayload);
        Assert.Contains(raw,provider.CreateProtector("Stayholm.EmailOutbox.v1").Unprotect(stored.ProtectedPayload));
    }
    [Fact]public async Task LockoutAndLegacySessionDefaultsAreRespected()
    {
        var user=await f.Accounts.ValidateSessionAsync(f.Owner);
        for(var i=0;i<5;i++)Assert.Null(await f.Accounts.AuthenticateAsync(user!.Email,"wrong-password"));
        Assert.Null(await f.Accounts.AuthenticateAsync(user!.Email,PhaseTwoFixture.Password));
        await f.Db.Collection<AppUser>(f.Settings.Value.AppUserCollectionName).UpdateOneAsync(x=>x.AppUserId==f.Other,Builders<AppUser>.Update.Unset(x=>x.SecurityStamp));
        Assert.Equal("",(await f.Accounts.ValidateSessionAsync(f.Other))!.SecurityStamp);
    }
}


