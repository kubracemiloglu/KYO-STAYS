using System.Collections.Concurrent;
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Entities;
using Stayholm.Mapping;
using Stayholm.Infrastructure;
using Stayholm.Settings;
using Stayholm.Dtos.MemberDtos;
using Stayholm.Services.Abstract;
using Stayholm.Services.Concrete;
using Xunit;
namespace Stayholm.Tests;
public sealed class PhaseTwoFixture : IAsyncLifetime
{
    public string Prefix {get;}="p2_"+Guid.NewGuid().ToString("N")+"_";
    public MongoContext Db {get;}
    public IOptions<DatabaseSettings> Settings {get;}
    public IOptions<PhaseTwoOptions> Options {get;}
    public IOptions<ReservationOptions> ReservationOptions {get;}
    public MutableClock Clock {get;}=new();
    public CaptureEmail Email {get;}=new();
    public IMapper Mapper {get;}=new MapperConfiguration(c=>{c.AddProfile<GeneralMapping>();c.AddProfile<PhaseTwoMapping>();}).CreateMapper();
    public string Owner {get;}=ObjectId.GenerateNewId().ToString();
    public string Other {get;}=ObjectId.GenerateNewId().ToString();
    public string House {get;}=ObjectId.GenerateNewId().ToString();
    public string Category {get;}=ObjectId.GenerateNewId().ToString();
    public static readonly string Password = NewPassword();
    internal static string NewPassword() => Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
    public PhaseTwoFixture()
    {
        Settings=Microsoft.Extensions.Options.Options.Create(new DatabaseSettings{ConnectionString="mongodb://localhost:27017",DatabaseName="StayholmTestDb",AppUserCollectionName=Prefix+"Users",HouseCollectionName=Prefix+"Houses",CategoryCollectionName=Prefix+"Categories",ReviewCollectionName=Prefix+"Reviews",ReservationCollectionName=Prefix+"Reservations",CancellationCollectionName=Prefix+"Cancellations",RefundCollectionName=Prefix+"Refunds",ActivityLogCollectionName=Prefix+"Activities"});
        Options=Microsoft.Extensions.Options.Options.Create(new PhaseTwoOptions{CollectionPrefix=Prefix,ResetMinutes=5,VerificationMinutes=60,TokenRequestCooldownSeconds=60});
        ReservationOptions=Microsoft.Extensions.Options.Options.Create(new ReservationOptions{CalendarCollectionName=Prefix+"Calendars"});
        Db=new MongoContext(Settings);
    }
    public MembershipService Membership=>new(Db,Options,new PasswordHasher<AppUser>(),Email,Clock);
    public AccountService Accounts=>new(Db,new PasswordHasher<AppUser>());
    public NotificationService Notifications=>new(Db,Options);
    public BookingService Booking=>new(Db,ReservationOptions,Clock,Notifications);
    public PhaseOneQueryService Query=>new(Db,Mapper,ReservationOptions);
    public ReviewService Reviews=>new(Mapper,Settings,Db);
    public MemberService Members=>new(Db,Options,Mapper,Query,Booking,Reviews);
    public CatalogService Catalog=>new(Db,Options,Mapper);
    public EngagementService Engagement=>new(Db,Options,Email,Clock);
    public IMongoCollection<T> Collection<T>(string name)=>Db.Collection<T>(Prefix+name);
    public async Task InitializeAsync()
    {
        Assert.Equal("StayholmTestDb",Db.Settings.DatabaseName);
        foreach(var id in new[]{Owner,Other}){
            var user=new AppUser{AppUserId=id,Name=id==Owner?"Owner":"Other",Surname="Test",Email=id+"@example.invalid",IsActive=true,Role="Customer",IsEmailConfirmed=true,SecurityStamp=MemberSecurity.Stamp(),CreatedDate=Clock.GetUtcNow().UtcDateTime,PasswordHash=""};
            user.PasswordHash=new PasswordHasher<AppUser>().HashPassword(user,Password);await Db.Collection<AppUser>(Settings.Value.AppUserCollectionName).InsertOneAsync(user);
        }
        await Db.Collection<Category>(Settings.Value.CategoryCollectionName).InsertOneAsync(new Category{CategoryId=Category,CategoryName="Test category",CategoryIcon="i-home",IsActive=true});
        await Db.Collection<House>(Settings.Value.HouseCollectionName).InsertOneAsync(new House{HouseId=House,Title="Test stay",Description="Phase 2 test stay",City="Kyoto",District="Test area",CategoryId=Category,PricePerNight=10000,GuestCapacity=4,IsActive=true,PublicationStatus="Published",Amenities=[],ImageUrls=[]});
    }
    public async Task DisposeAsync()
    {
        if(Db.Settings.DatabaseName!="StayholmTestDb")throw new InvalidOperationException("Test guard");
        using var cursor=await Db.Database.ListCollectionNamesAsync();
        foreach(var name in await cursor.ToListAsync())if(name.StartsWith(Prefix,StringComparison.Ordinal))await Db.Database.DropCollectionAsync(name);
    }
    public async Task<AppUser> Register(string address="new@example.invalid")
    {
        await Membership.RegisterAsync(new RegisterDto{Name="New",Surname="Member",Email=address,Password=Password,ConfirmPassword=Password},"en-US");
        return await Db.Collection<AppUser>(Settings.Value.AppUserCollectionName).Find(x=>x.Email==address).FirstAsync();
    }
    public static string Raw(EmailEnvelope envelope)=>QueryHelpers.ParseQuery(new Uri(envelope.Link).Query)["token"].ToString();
    public sealed class MutableClock : TimeProvider
    {
        private DateTimeOffset now=DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow()=>now;
        public void Advance(TimeSpan amount)=>now=now.Add(amount);
    }
    public sealed class CaptureEmail : IEmailService
    {
        public ConcurrentQueue<EmailEnvelope> Messages {get;}=new();
        public bool Fail {get;set;}
        public Task<EmailQueueResult> QueueAsync(EmailEnvelope message)
        {
            if(Fail)throw new InvalidOperationException("Injected mail queue failure");
            Messages.Enqueue(message);return Task.FromResult(new EmailQueueResult("AwaitingTransport"));
        }
    }
}

