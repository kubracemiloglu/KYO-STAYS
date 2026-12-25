using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.ReservationDtos;
using Stayholm.Dtos.ReviewDtos;
using Stayholm.Entities;
using Stayholm.Infrastructure;
using Stayholm.Mapping;
using Stayholm.Models;
using Stayholm.Services.Concrete;
using Stayholm.Settings;
using Xunit;
namespace Stayholm.Tests;
public sealed class MongoWorkflowTests : IAsyncLifetime
{
    private readonly string generatedPassword1 = PhaseTwoFixture.NewPassword();
    private readonly string generatedPassword2 = PhaseTwoFixture.NewPassword();
    private readonly string prefix="phase1_"+Guid.NewGuid().ToString("N")+"_";
    private readonly MongoContext db;
    private readonly IOptions<DatabaseSettings> settings;
    private readonly IOptions<ReservationOptions> options;
    private readonly MutableClock clock=new();
    private readonly IMapper mapper=new MapperConfiguration(c=>c.AddProfile<GeneralMapping>()).CreateMapper();
    private readonly string user=ObjectId.GenerateNewId().ToString(),house=ObjectId.GenerateNewId().ToString(),category=ObjectId.GenerateNewId().ToString();
    private BookingService Booking=>new(db,options,clock);
    public MongoWorkflowTests()
    {
        settings=Options.Create(new DatabaseSettings{ConnectionString="mongodb://localhost:27017",DatabaseName="StayholmTestDb",
            CategoryCollectionName=prefix+"Categories",HouseCollectionName=prefix+"Houses",AppUserCollectionName=prefix+"AppUsers",ReviewCollectionName=prefix+"Reviews",
            ReservationCollectionName=prefix+"Reservations",CancellationCollectionName=prefix+"Cancellations",RefundCollectionName=prefix+"Refunds",ActivityLogCollectionName=prefix+"Activities"});
        options=Options.Create(new ReservationOptions{CalendarCollectionName=prefix+"Calendars",HoldMinutes=15});
        db=new MongoContext(settings);
    }
    public async Task InitializeAsync()
    {
        Assert.Equal("StayholmTestDb",db.Settings.DatabaseName);
        await db.Database.RunCommandAsync<BsonDocument>(new BsonDocument("ping",1));
        await db.Collection<Category>(settings.Value.CategoryCollectionName).InsertOneAsync(new Category{CategoryId=category,CategoryName="Test category",CategoryIcon="i-home",IsActive=true});
        await db.Collection<AppUser>(settings.Value.AppUserCollectionName).InsertOneAsync(new AppUser{AppUserId=user,Name="Test",Surname="User",Email=user+"@example.invalid",PasswordHash="",Role="Customer",IsActive=true});
        await db.Collection<House>(settings.Value.HouseCollectionName).InsertOneAsync(new House{HouseId=house,Title="Test stay",Description="Test description",City="Kyoto",District="Gion",CategoryId=category,PricePerNight=12000,GuestCapacity=4,IsActive=true,Amenities=[],ImageUrls=[],PublicationStatus="Published"});
    }
    public async Task DisposeAsync()
    {
        if(db.Settings.DatabaseName!="StayholmTestDb")throw new InvalidOperationException("Test database guard");
        using var names=await db.Database.ListCollectionNamesAsync();
        foreach(var name in await names.ToListAsync())if(name.StartsWith(prefix,StringComparison.Ordinal))await db.Database.DropCollectionAsync(name);
    }
    private CreateReservationDto Request(int offset=10)=>new(){HouseId=house,AppUserId=user,CheckInDate=BookingRules.TokyoToday.AddDays(offset),CheckOutDate=BookingRules.TokyoToday.AddDays(offset+2),GuestCount=2,TotalPrice=1,Status="Completed"};
    [Fact]public async Task ConcurrentOverlappingHoldsHaveExactlyOneWinner()
    {
        var outcomes=await Task.WhenAll(Enumerable.Range(0,20).Select(async _=>{try{await Booking.HoldAsync(Request(),user);return true;}catch(DomainException e)when(e.Code is "DatesUnavailable" or "BookingBusy"){return false;}}));
        Assert.Equal(1,outcomes.Count(x=>x));
    }
    [Fact]public async Task IndependentServicesShareAtomicCalendar()
    {
        var one=new BookingService(new MongoContext(settings),options,clock);var two=Booking;
        var outcomes=await Task.WhenAll(new[]{one,two}.Select(async b=>{try{return await b.HoldAsync(Request(),user);}catch(DomainException){return null;}}));
        Assert.Single(outcomes.Where(x=>x!=null));
    }
    [Fact]public async Task QuoteIsServerCalculatedAndCommitIsIdempotent()
    {
        var hold=await Booking.HoldAsync(Request(),user);Assert.Equal(24000,hold.TotalPrice);
        var first=await Booking.CommitAsync(house,hold.HoldId,user);var second=await Booking.CommitAsync(house,hold.HoldId,user);
        Assert.Equal(first.ReservationId,second.ReservationId);Assert.Equal("Pending",first.Status);Assert.Equal(12000,first.PricePerNight);
        Assert.Equal(1,await db.Collection<Reservation>(settings.Value.ReservationCollectionName).CountDocumentsAsync(FilterDefinition<Reservation>.Empty));
    }
    [Fact]public async Task ConcurrentCommitCreatesOneReservation()
    {
        var hold=await Booking.HoldAsync(Request(),user);
        var results=await Task.WhenAll(Enumerable.Range(0,12).Select(_=>Booking.CommitAsync(house,hold.HoldId,user)));
        Assert.Single(results.Select(x=>x.ReservationId).Distinct());
    }
    [Fact]public async Task ExpiredHoldDoesNotBlockButCommittedPendingDoes()
    {
        var hold=await Booking.HoldAsync(Request(),user);clock.Advance(TimeSpan.FromMinutes(16));
        await Assert.ThrowsAsync<DomainException>(()=>Booking.CommitAsync(house,hold.HoldId,user));
        var next=await Booking.HoldAsync(Request(),user);await Booking.CommitAsync(house,next.HoldId,user);clock.Advance(TimeSpan.FromMinutes(16));
        Assert.False(await Booking.IsAvailableAsync(house,next.CheckIn,next.CheckOut));
    }
    [Fact]public async Task CancelledBookingReleasesDatesAndAdjacentDatesWork()
    {
        var hold=await Booking.HoldAsync(Request(),user);var r=await Booking.CommitAsync(house,hold.HoldId,user);
        var next=Request(12);await Booking.HoldAsync(next,user);
        await Booking.ChangeStatusAsync(r.ReservationId,"Cancelled",user);
        Assert.True(await Booking.IsAvailableAsync(house,hold.CheckIn,hold.CheckOut));
    }
    [Fact]public async Task HoldBelongsToItsUser()
    {
        var hold=await Booking.HoldAsync(Request(),user);
        await Assert.ThrowsAsync<DomainException>(()=>Booking.CommitAsync(house,hold.HoldId,ObjectId.GenerateNewId().ToString()));
    }
    [Fact]public async Task MissingHoldDoesNotCreateCalendar()
    {
        await Assert.ThrowsAsync<DomainException>(() => Booking.CommitAsync(house, new string('a',64), user));
        Assert.False(await db.Collection<BookingCalendar>(options.Value.CalendarCollectionName).Find(x=>x.HouseId==house).AnyAsync());
    }
    [Fact]public async Task ReconciliationRepairsOnlyMissingNotificationAndPreservesReadState()
    {
        var notes = new NotificationService(db, Options.Create(new PhaseTwoOptions { CollectionPrefix = prefix }));
        var service = new BookingService(db, options, clock, notes);
        var hold = await service.HoldAsync(Request(), user);
        await service.CommitAsync(house, hold.HoldId, user);
        var note = Assert.Single(await notes.ListAsync(user));
        await db.Collection<Notification>(prefix+"Notifications").DeleteOneAsync(x=>x.NotificationId==note.NotificationId);
        await service.ReconcileAsync();
        Assert.Equal(note.NotificationId, Assert.Single(await notes.ListAsync(user)).NotificationId);
        await notes.MarkReadAsync(user, note.NotificationId);
        await service.ReconcileAsync();
        Assert.NotNull(Assert.Single(await notes.ListAsync(user)).ReadUtc);
    }
    [Fact]public async Task ReconciliationRepairsMissingProjection()
    {
        var hold=await Booking.HoldAsync(Request(),user);var r=await Booking.CommitAsync(house,hold.HoldId,user);
        await db.Collection<Reservation>(settings.Value.ReservationCollectionName).DeleteOneAsync(x=>x.ReservationId==r.ReservationId);
        await Booking.ReconcileAsync();Assert.NotNull(await db.Collection<Reservation>(settings.Value.ReservationCollectionName).Find(x=>x.ReservationId==r.ReservationId).FirstOrDefaultAsync());
    }
    [Fact]public async Task CancellationAndRefundAreIdempotentSimulations()
    {
        var hold=await Booking.HoldAsync(Request(),user);var r=await Booking.CommitAsync(house,hold.HoldId,user);
        var service=new CancellationService(db,Booking);await service.RequestAsync(r.ReservationId,"Test cancellation",user,false);
        await service.DecideAsync(r.ReservationId,true,user);await service.DecideAsync(r.ReservationId,true,user);
        await service.UpdateRefundAsync(r.ReservationId,true);await service.UpdateRefundAsync(r.ReservationId,true);
        Assert.Equal("Cancelled",(await Booking.FindAsync(r.ReservationId))!.Status);
        var refunds=await db.Collection<Refund>(settings.Value.RefundCollectionName).Find(FilterDefinition<Refund>.Empty).ToListAsync();
        Assert.Single(refunds);Assert.Equal(24000,refunds[0].Amount);Assert.Equal("Simulated",refunds[0].Status);
    }
    [Fact]public async Task PasswordIsHashedAndSafeDtoExcludesIt()
    {
        var accounts=new AccountService(db,new PasswordHasher<AppUser>());
        await accounts.SaveAsync(new UserEditModel{Name="New",Surname="User",Email="new@example.invalid",Password=generatedPassword1,Role="Customer",IsActive=true});
        var stored=await db.Collection<AppUser>(settings.Value.AppUserCollectionName).Find(x=>x.Email=="new@example.invalid").FirstAsync();
        Assert.NotEqual(generatedPassword1,stored.PasswordHash);
        Assert.NotNull(await accounts.AuthenticateAsync("new@example.invalid",generatedPassword1));
        Assert.Null(await accounts.AuthenticateAsync("new@example.invalid","wrong-password"));
    }
    [Fact]public async Task BatchRelationshipsAndPublicFiltersReturnRealRecords()
    {
        var hold=await Booking.HoldAsync(Request(),user);await Booking.CommitAsync(house,hold.HoldId,user);
        var query=new PhaseOneQueryService(db,mapper,options);
        var result=await query.SearchAsync(new HouseSearchModel{MinPrice=10000,MaxPrice=13000,Guests=2,CategoryId=category});
        Assert.Single(result.Houses);Assert.Empty((await query.SearchAsync(new HouseSearchModel{Guests=5})).Houses);
        var rows=mapper.Map<List<Stayholm.Dtos.ReservationDtos.ResultReservationDto>>(await db.Collection<Reservation>(settings.Value.ReservationCollectionName).Find(FilterDefinition<Reservation>.Empty).ToListAsync());
        await query.EnrichReservationsAsync(rows);Assert.Equal("Test User",rows[0].UserName);Assert.Equal("Test stay",rows[0].HouseTitle);
        Assert.Empty((await query.SearchAsync(new HouseSearchModel{CheckIn=hold.CheckIn,CheckOut=hold.CheckOut})).Houses);
    }
    [Fact]public async Task CategoryCannotBeDeletedWhileReferenced()
    {
        var service=new CategoryService(mapper,settings,db);var error=await Assert.ThrowsAsync<DomainException>(()=>service.DeleteCategoryAsync(category));Assert.Equal("CategoryInUse",error.Code);
    }
    [Fact]public async Task CategoryAndHouseCrudPreserveUnknownCourseFields()
    {
        var categories=new CategoryService(mapper,settings,db);
        await categories.CreateCategoryAsync(new Stayholm.Dtos.CategoryDtos.CreateCategoryDto{CategoryName="Temporary",CategoryIcon="i-home",IsActive=true});
        var newCategory=(await categories.GetAllCategoriesAsync()).Single(x=>x.CategoryName=="Temporary");
        await categories.UpdateCategoryAsync(new Stayholm.Dtos.CategoryDtos.UpdateCategoryDto{CategoryId=newCategory.CategoryId,CategoryName="Updated",CategoryIcon="i-home",IsActive=true});
        Assert.Equal("Updated",(await categories.GetCategoryByIdAsync(newCategory.CategoryId)).CategoryName);
        await categories.DeleteCategoryAsync(newCategory.CategoryId);Assert.Null(await categories.GetCategoryByIdAsync(newCategory.CategoryId));
        var raw=db.Collection<BsonDocument>(settings.Value.HouseCollectionName);
        await raw.UpdateOneAsync(new BsonDocument("_id",ObjectId.Parse(house)),new BsonDocument("$set",new BsonDocument("CourseNote","preserve")));
        var houses=new HouseService(mapper,settings,db,reservation:options);var dto=await houses.GetHouseByIdAsync(house);
        var update=mapper.Map<Stayholm.Dtos.HouseDtos.UpdateHouseDto>(mapper.Map<House>(dto));update.Title="Updated stay";
        await houses.UpdateHouseAsync(update);
        Assert.Equal("preserve",(await raw.Find(new BsonDocument("_id",ObjectId.Parse(house))).FirstAsync())["CourseNote"].AsString);
        await houses.DeleteHouseAsync(house);Assert.Null(await houses.GetHouseByIdAsync(house));
    }
    [Fact]public async Task OnlyApprovedVerifiedReviewsArePublic()
    {
        var id=ObjectId.GenerateNewId().ToString();
        await db.Collection<Reservation>(settings.Value.ReservationCollectionName).InsertOneAsync(new Reservation{ReservationId=id,HouseId=house,AppUserId=user,CheckInDate=BookingRules.TokyoToday.AddDays(-3),CheckOutDate=BookingRules.TokyoToday.AddDays(-1),GuestCount=2,Status="Completed",CreatedDate=DateTime.UtcNow});
        var reviews=new ReviewService(mapper,settings,db);var query=new PhaseOneQueryService(db,mapper,options);
        await reviews.CreateReviewAsync(new CreateReviewDto{HouseId=house,AppUserId=user,ReservationId=id,Rating=5,Comment="Verified test review comment"});
        Assert.Empty(await query.ReviewsAsync(house,true));
        var review=(await reviews.GetAllReviewsAsync()).Single();await reviews.ModerateAsync(review.ReviewId,"Approved","Thank you");
        var published=Assert.Single(await query.ReviewsAsync(house,true));Assert.True(published.IsVerifiedStay);Assert.Equal("Test User",published.UserName);Assert.Equal("Thank you",published.AdminReply);
        await reviews.ModerateAsync(review.ReviewId,"Hidden",null);Assert.Empty(await query.ReviewsAsync(house,true));
        await reviews.DeleteReviewAsync(review.ReviewId);Assert.Empty(await reviews.GetAllReviewsAsync());
    }
    [Fact]public async Task ConcurrentDuplicateEmailIsRejectedByUniqueIndex()
    {
        var accounts=new AccountService(db,new PasswordHasher<AppUser>());
        var results=await Task.WhenAll(Enumerable.Range(0,8).Select(async _=>{try{await accounts.SaveAsync(new UserEditModel{Name="Duplicate",Surname="Test",Email="duplicate@example.invalid",Password=generatedPassword2,Role="Customer",IsActive=true});return true;}catch(DomainException){return false;}catch(MongoWriteException){return false;}}));
        Assert.Equal(1,results.Count(x=>x));
    }
    public sealed class MutableClock : TimeProvider
    {
        private DateTimeOffset now=DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow()=>now;
        public void Advance(TimeSpan span)=>now=now.Add(span);
    }
}


