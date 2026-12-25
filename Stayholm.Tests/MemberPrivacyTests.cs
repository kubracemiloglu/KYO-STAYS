using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.MemberDtos;
using Stayholm.Dtos.ReservationDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Concrete;
using Xunit;
namespace Stayholm.Tests;
public sealed class MemberPrivacyTests : IAsyncLifetime
{
    private readonly PhaseTwoFixture f=new();
    public Task InitializeAsync()=>f.InitializeAsync();public Task DisposeAsync()=>f.DisposeAsync();
    private async Task<Reservation> Book()
    {
        var hold=await f.Booking.HoldAsync(new CreateReservationDto{HouseId=f.House,AppUserId=f.Owner,CheckInDate=BookingRules.TokyoToday.AddDays(10),CheckOutDate=BookingRules.TokyoToday.AddDays(12),GuestCount=2},f.Owner);
        return await f.Booking.CommitAsync(f.House,hold.HoldId,f.Owner);
    }
    [Fact]public async Task TripsAndPrivateDetailsAreOwnerScoped()
    {
        var booking=await Book();Assert.Single((await f.Members.TripsAsync(f.Owner,"upcoming")).Trips);Assert.Empty((await f.Members.TripsAsync(f.Other,"all")).Trips);
        await Assert.ThrowsAsync<DomainException>(()=>f.Members.TripAsync(f.Other,booking.ReservationId));
        Assert.Equal(booking.ReservationId,(await f.Members.TripAsync(f.Owner,booking.ReservationId)).ReservationId);
    }
    [Fact]public async Task FavoritesAreUniqueUnderConcurrencyAndPrivate()
    {
        await Task.WhenAll(Enumerable.Range(0,20).Select(_=>f.Members.SetFavoriteAsync(f.Owner,f.House,true)));
        Assert.Single(await f.Members.FavoritesAsync(f.Owner));Assert.Empty(await f.Members.FavoritesAsync(f.Other));
        await f.Members.SetFavoriteAsync(f.Other,f.House,false);Assert.Single(await f.Members.FavoritesAsync(f.Owner));
        await f.Members.SetFavoriteAsync(f.Owner,f.House,false);Assert.Empty(await f.Members.FavoritesAsync(f.Owner));
    }
    [Fact]public async Task ComparisonLimitIsAtomicAcrossParallelRequests()
    {
        var ids=new List<string>();
        for(var i=0;i<8;i++){var id=ObjectId.GenerateNewId().ToString();ids.Add(id);await f.Db.Collection<House>(f.Settings.Value.HouseCollectionName).InsertOneAsync(new House{HouseId=id,Title="Compare "+i,Description="Test",City="Kyoto",District="Test",CategoryId=f.Category,PricePerNight=10000,GuestCapacity=2,IsActive=true,PublicationStatus="Published",Amenities=[],ImageUrls=[]});}
        var results=await Task.WhenAll(ids.Select(async id=>{try{await f.Members.SetComparisonAsync(f.Owner,id,true);return true;}catch(DomainException){return false;}}));
        Assert.Equal(4,results.Count(x=>x));Assert.Equal(4,(await f.Members.ComparisonAsync(f.Owner)).Count);Assert.Empty(await f.Members.ComparisonAsync(f.Other));
    }
    [Fact]public async Task NotificationsCannotBeReadByAnotherUser()
    {
        await Book();var note=Assert.Single(await f.Notifications.ListAsync(f.Owner));Assert.Empty(await f.Notifications.ListAsync(f.Other));
        await Assert.ThrowsAsync<DomainException>(()=>f.Notifications.MarkReadAsync(f.Other,note.NotificationId));await f.Notifications.MarkReadAsync(f.Owner,note.NotificationId);
        Assert.NotNull((await f.Notifications.ListAsync(f.Owner)).Single().ReadUtc);
    }
    [Fact]public async Task CancellationAndRefundScreensAreOwnerScoped()
    {
        var booking=await Book();var service=new CancellationService(f.Db,f.Booking,f.Notifications);
        await Assert.ThrowsAsync<DomainException>(()=>service.RequestAsync(booking.ReservationId,"Not my booking",f.Other,false));
        await service.RequestAsync(booking.ReservationId,"Owner cancellation",f.Owner,false);await service.DecideAsync(booking.ReservationId,true,f.Owner);await service.UpdateRefundAsync(booking.ReservationId,true);
        Assert.Single((await f.Members.CancellationsAsync(f.Owner)).Requests);Assert.Single((await f.Members.CancellationsAsync(f.Owner)).Refunds);Assert.Empty((await f.Members.CancellationsAsync(f.Other)).Requests);
        Assert.Contains(await f.Notifications.ListAsync(f.Owner),x=>x.MessageKey=="RefundNotification");
    }
    [Fact]public async Task ReviewOwnershipAndEditModerationAreEnforced()
    {
        var id=ObjectId.GenerateNewId().ToString();
        await f.Db.Collection<Reservation>(f.Settings.Value.ReservationCollectionName).InsertOneAsync(new Reservation{ReservationId=id,HouseId=f.House,AppUserId=f.Owner,Status="Completed",CheckInDate=BookingRules.TokyoToday.AddDays(-4),CheckOutDate=BookingRules.TokyoToday.AddDays(-2),CreatedDate=DateTime.UtcNow});
        var dto=new MemberReviewDto{ReservationId=id,Rating=5,Comment="A detailed verified stay review"};
        await Assert.ThrowsAsync<DomainException>(()=>f.Members.SaveReviewAsync(f.Other,null,dto));await f.Members.SaveReviewAsync(f.Owner,null,dto);
        var review=Assert.Single(await f.Members.ReviewsAsync(f.Owner));Assert.Equal(review.ReviewId,(await f.Members.TripAsync(f.Owner,dto.ReservationId)).ExistingReviewId);await f.Reviews.ModerateAsync(review.ReviewId,"Approved","Thanks");
        await Assert.ThrowsAsync<DomainException>(()=>f.Members.DeleteReviewAsync(f.Other,review.ReviewId,0));
        dto.Version=(await f.Members.ReviewAsync(f.Owner,review.ReviewId)).ReviewVersion;dto.Comment="Edited review requiring approval";await f.Members.SaveReviewAsync(f.Owner,review.ReviewId,dto);
        var updated=await f.Members.ReviewAsync(f.Owner,review.ReviewId);Assert.Equal("Pending",updated.Status);Assert.Null(updated.AdminReply);Assert.Equal(2,updated.ReviewVersion);
        await Assert.ThrowsAsync<DomainException>(()=>f.Members.SaveReviewAsync(f.Owner,review.ReviewId,dto));
    }
    [Fact]public async Task ProfileAndPreferencesDoNotModifyRoleOrOthers()
    {
        await f.Membership.SaveProfileAsync(f.Owner,new ProfileDto{Name="Changed",Surname="Owner",City="Kyoto",ProfileImageUrl="/images/house-placeholder.svg"});
        Assert.Equal("Other",(await f.Membership.ProfileAsync(f.Other)).Name);
        Assert.Equal("Customer",(await f.Accounts.ValidateSessionAsync(f.Owner))!.Role);
        await f.Membership.SavePreferencesAsync(f.Owner,new PreferencesDto{Culture="ja-JP",DisplayCurrency="JPY",EmailNotifications=true});
        Assert.Equal("ja-JP",(await f.Membership.PreferencesAsync(f.Owner)).Culture);Assert.Equal("tr-TR",(await f.Membership.PreferencesAsync(f.Other)).Culture);
        await Assert.ThrowsAsync<DomainException>(()=>f.Membership.SaveProfileAsync(f.Owner,new ProfileDto{Name="Bad",Surname="Image",ProfileImageUrl="javascript:alert(1)"}));
    }
    [Fact]public async Task StaleAdminApprovalCannotPublishNewMemberContent()
    {
        var id=ObjectId.GenerateNewId().ToString();await f.Db.Collection<Reservation>(f.Settings.Value.ReservationCollectionName).InsertOneAsync(new Reservation{ReservationId=id,HouseId=f.House,AppUserId=f.Owner,Status="Completed",CheckInDate=BookingRules.TokyoToday.AddDays(-4),CheckOutDate=BookingRules.TokyoToday.AddDays(-2),CreatedDate=DateTime.UtcNow});
        var dto=new MemberReviewDto{ReservationId=id,Rating=5,Comment="Initial review for moderation"};await f.Members.SaveReviewAsync(f.Owner,null,dto);var review=(await f.Members.ReviewsAsync(f.Owner)).Single();
        dto.Comment="New content awaiting moderation";await f.Members.SaveReviewAsync(f.Owner,review.ReviewId,dto);
        await Assert.ThrowsAsync<DomainException>(()=>f.Reviews.ModerateVersionedAsync(review.ReviewId,"Approved",null,0));Assert.Equal("Pending",(await f.Members.ReviewAsync(f.Owner,review.ReviewId)).Status);
        await f.Reviews.ModerateVersionedAsync(review.ReviewId,"Approved",null,1);Assert.Equal("Approved",(await f.Members.ReviewAsync(f.Owner,review.ReviewId)).Status);
    }
    [Fact]public async Task CustomNotificationsAreIdempotentLocalizedAndRecipientScoped()
    {
        var dto=new Stayholm.Dtos.EngagementDtos.PublishNotificationDto{AppUserId=f.Owner,OperationId=Guid.NewGuid().ToString("N"),Message="A platform announcement",Messages=new(){{"ja-JP","お知らせ"}}};
        await Task.WhenAll(Enumerable.Range(0,10).Select(_=>f.Notifications.PublishCustomAsync(dto)));
        var note=Assert.Single(await f.Notifications.ListAsync(f.Owner));Assert.Equal("お知らせ",note.Messages["ja-JP"]);Assert.Empty(await f.Notifications.ListAsync(f.Other));
        Assert.Single((await f.Engagement.AdminListAsync("notifications")).Notifications);
    }
}


