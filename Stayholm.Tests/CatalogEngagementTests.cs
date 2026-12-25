using MongoDB.Driver;
using Stayholm.Entities;
using Stayholm.Dtos.CatalogDtos;
using Stayholm.Dtos.EngagementDtos;
using Stayholm.Dtos.HouseDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Concrete;
using Xunit;
namespace Stayholm.Tests;
public sealed class CatalogEngagementTests : IAsyncLifetime
{
    private readonly PhaseTwoFixture f=new();
    public Task InitializeAsync()=>f.InitializeAsync();public Task DisposeAsync()=>f.DisposeAsync();
    [Theory][InlineData("districts")][InlineData("amenities")][InlineData("attractions")][InlineData("guides")][InlineData("faq")][InlineData("settings")][InlineData("content")]
    public async Task EveryContentModuleSupportsCrudAndOptimisticConcurrency(string module)
    {
        var dto=new CatalogDto{Title="Test "+module,Body="Localized test content",Kind=module=="districts"?"TouristArea":"",Key=module=="settings"?"ContactEmail":module=="content"?"About":null,Value=module=="settings"?"contact@example.invalid":null,Titles=new(){{"ja-JP","テスト"}}};
        await f.Catalog.SaveAsync(module,dto);var created=Assert.Single((await f.Catalog.ListAsync(module)).Items);Assert.Equal("テスト",created.Titles["ja-JP"]);
        created.Title="Edited";await f.Catalog.SaveAsync(module,created);await Assert.ThrowsAsync<DomainException>(()=>f.Catalog.SaveAsync(module,created));
        var edited=await f.Catalog.FindAsync(module,created.Id!);Assert.Equal(2,edited!.Version);Assert.Equal("Edited",edited.Title);
        await f.Catalog.DeleteAsync(module,edited.Id!,edited.Version);Assert.Null(await f.Catalog.FindAsync(module,edited.Id!));
    }
    [Fact]public async Task DistrictTypesAndHouseReferencesAreValidatedWithoutDeletingUsedRecords()
    {
        await f.Catalog.SaveAsync("districts",new CatalogDto{Title="Ward",Kind="OfficialWard"});
        var ward=(await f.Catalog.ListAsync("districts")).Items.Single();
        await f.Catalog.SaveAsync("districts",new CatalogDto{Title="Tourist area",Kind="TouristArea",ParentDistrictId=ward.Id});
        var area=(await f.Catalog.ListAsync("districts")).Items.Single(x=>x.Title=="Tourist area");
        await f.Catalog.SaveAsync("amenities",new CatalogDto{Title="Wi-Fi"});var amenity=(await f.Catalog.ListAsync("amenities")).Items.Single();
        var houses=new HouseService(f.Mapper,f.Settings,f.Db,f.Options,f.ReservationOptions);var house=await houses.GetHouseByIdAsync(f.House);
        var dto=f.Mapper.Map<UpdateHouseDto>(f.Mapper.Map<MYAcademy_AirbnbProject.Entities.House>(house));dto.DistrictId=area.Id;dto.AmenityIds=[amenity.Id!];await houses.UpdateHouseAsync(dto);
        var updated=await houses.GetHouseByIdAsync(f.House);Assert.Equal("Tourist area",updated.District);Assert.Contains("Wi-Fi",updated.Amenities);
        await Assert.ThrowsAsync<DomainException>(()=>f.Catalog.DeleteAsync("districts",ward.Id!,ward.Version));
        await Assert.ThrowsAsync<DomainException>(()=>f.Catalog.DeleteAsync("districts",area.Id!,area.Version));
        await Assert.ThrowsAsync<DomainException>(()=>f.Catalog.DeleteAsync("amenities",amenity.Id!,amenity.Version));
        await Assert.ThrowsAsync<DomainException>(()=>f.Catalog.SaveAsync("districts",new CatalogDto{Title="Invalid parent",Kind="TouristArea",ParentDistrictId=area.Id}));
    }
    [Fact]public async Task InactiveContentIsNotPublicAndUnsafeSettingsAreRejected()
    {
        await f.Catalog.SaveAsync("guides",new CatalogDto{Title="Draft guide",Body="Draft",IsActive=false});Assert.Empty((await f.Catalog.ListAsync("guides",publishedOnly:true)).Items);
        await Assert.ThrowsAsync<DomainException>(()=>f.Catalog.SaveAsync("settings",new CatalogDto{Title="Invalid",Key="GeminiApiKey",Value="not-a-secret"}));
        await Assert.ThrowsAsync<DomainException>(()=>f.Catalog.SaveAsync("settings",new CatalogDto{Title="Bad time",Key="DefaultCheckIn",Value="25:99"}));
        await f.Catalog.SaveAsync("settings",new CatalogDto{Title="Check in",Key="DefaultCheckIn",Value="15:00"});
        Assert.Equal("15:00",(await new PortalSettingsService(f.Db,f.Options).GetAsync()).DefaultCheckIn);
    }
    [Fact]public async Task TouristAreaCanReferenceMultipleAdministrativeWards()
    {
        await f.Catalog.SaveAsync("districts",new CatalogDto{Title="Ward A",Kind="OfficialWard"});await f.Catalog.SaveAsync("districts",new CatalogDto{Title="Ward B",Kind="OfficialWard"});
        var wards=(await f.Catalog.ListAsync("districts")).Items;await f.Catalog.SaveAsync("districts",new CatalogDto{Title="Shared tourist area",Kind="TouristArea",WardIds=wards.Select(x=>x.Id!).ToList()});
        Assert.Equal(2,(await f.Catalog.ListAsync("districts")).Items.Single(x=>x.Kind=="TouristArea").WardIds.Count);
        await Assert.ThrowsAsync<DomainException>(()=>f.Catalog.DeleteAsync("districts",wards[0].Id!,wards[0].Version));
    }
    [Fact]public async Task NewsletterRequiresConsentAndConfirmationIsSingleUse()
    {
        await Assert.ThrowsAsync<DomainException>(()=>f.Engagement.SubscribeAsync(new NewsletterDto{Email="reader@example.invalid",Consent=false},"en-US"));
        await Task.WhenAll(Enumerable.Range(0,10).Select(_=>f.Engagement.SubscribeAsync(new NewsletterDto{Email="reader@example.invalid",Consent=true},"en-US")));
        var subscriber=Assert.Single(await f.Collection<NewsletterSubscriber>("NewsletterSubscribers").Find(FilterDefinition<NewsletterSubscriber>.Empty).ToListAsync());
        Assert.Equal("Pending",subscriber.Status);var mail=Assert.Single(f.Email.Messages);
        var dto=new NewsletterTokenDto{Id=subscriber.Id,Token=PhaseTwoFixture.Raw(mail)};
        var results=await Task.WhenAll(Enumerable.Range(0,10).Select(async _=>{try{await f.Engagement.ConfirmNewsletterAsync(dto);return true;}catch(DomainException){return false;}}));
        Assert.Equal(1,results.Count(x=>x));var unsubscribe=f.Email.Messages.Last();
        await f.Engagement.UnsubscribeAsync(new NewsletterTokenDto{Id=subscriber.Id,Token=PhaseTwoFixture.Raw(unsubscribe)});
        await Assert.ThrowsAsync<DomainException>(()=>f.Engagement.UnsubscribeAsync(new NewsletterTokenDto{Id=subscriber.Id,Token=PhaseTwoFixture.Raw(unsubscribe)}));
    }
    [Fact]public async Task ExpiredNewsletterTokenIsRejected()
    {
        await f.Engagement.SubscribeAsync(new NewsletterDto{Email="reader@example.invalid",Consent=true},"en-US");var token=PhaseTwoFixture.Raw(f.Email.Messages.Single());f.Clock.Advance(TimeSpan.FromMinutes(61));
        await Assert.ThrowsAsync<DomainException>(()=>f.Engagement.ConfirmNewsletterAsync(new NewsletterTokenDto{Id=MemberSecurity.Hash("reader@example.invalid"),Token=token}));
    }
    [Fact]public async Task ContactReplyClaimIsVersionedAndQueueFailureCanBeRetried()
    {
        await f.Engagement.SubmitContactAsync(new ContactDto{Name="Test sender",Email="sender@example.invalid",Subject="A test question",Message="A detailed contact message"},null);
        var contact=(await f.Engagement.AdminListAsync("contact")).Contacts.Single();var dto=new ContactReplyDto{Id=contact.Id,Reply="A reply awaiting transport",Version=contact.Version};
        f.Email.Fail=true;await Assert.ThrowsAsync<InvalidOperationException>(()=>f.Engagement.ReplyAsync(dto));
        var claimed=(await f.Engagement.AdminListAsync("contact")).Contacts.Single();Assert.Equal("ReplyPreparing",claimed.Status);
        f.Email.Fail=false;dto.Version=claimed.Version;await f.Engagement.ReplyAsync(dto);
        Assert.Equal("ReplyQueued",(await f.Engagement.AdminListAsync("contact")).Contacts.Single().Status);Assert.Single(f.Email.Messages);
        dto.Version=contact.Version;await Assert.ThrowsAsync<DomainException>(()=>f.Engagement.ReplyAsync(dto));Assert.Single(f.Email.Messages);
    }
    [Fact]public async Task AdminMetadataNeverExposesTokenOrEncryptedMessageBody()
    {
        await f.Engagement.SubscribeAsync(new NewsletterDto{Email="reader@example.invalid",Consent=true},"ja-JP");
        var rows=await f.Engagement.AdminListAsync("newsletter");var json=System.Text.Json.JsonSerializer.Serialize(rows);
        Assert.DoesNotContain("ConfirmHash",json);Assert.DoesNotContain(PhaseTwoFixture.Raw(f.Email.Messages.Single()),json);
        await Assert.ThrowsAsync<DomainException>(()=>f.Engagement.AdminListAsync("unknown"));
    }
}


