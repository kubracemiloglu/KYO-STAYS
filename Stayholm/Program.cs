using Stayholm.Services.Integrations;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using MYAcademy_AirbnbProject.Entities;
using MYAcademy_StayholmProject.Services.Abstract;
using Stayholm;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using Stayholm.Services.Concrete;
using Stayholm.Settings;
using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
if(builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders();builder.Logging.AddConsole();builder.Logging.AddDebug();
    var protection=builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath,".data","keys")));
    if(OperatingSystem.IsWindows())protection.ProtectKeysWithDpapi();
}
builder.Services.Configure<DatabaseSettings>(builder.Configuration.GetSection("DatabaseSettingsKey"));
builder.Services.AddOptions<ReservationOptions>().Bind(builder.Configuration.GetSection("Reservation")).Validate(x=>x.HoldMinutes is >=1 and <=60,"HoldMinutes must be 1..60").ValidateOnStart();
builder.Services.AddAutoMapper(typeof(Program));
builder.Services.AddSingleton<MongoContext>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOptions<PhaseTwoOptions>().Bind(builder.Configuration.GetSection("PhaseTwo")).Validate(x=>x.VerificationMinutes is >=1 and <=1440 && x.ResetMinutes is >=1 and <=60 && x.TokenRequestCooldownSeconds is >=10 and <=3600,"Invalid token lifetime options").Validate(x=>Uri.TryCreate(x.PublicBaseUrl,UriKind.Absolute,out var uri)&&(uri.Scheme=="https"||uri.Scheme=="http"&&uri.IsLoopback)&&string.IsNullOrEmpty(uri.UserInfo),"Use HTTPS or loopback for PublicBaseUrl").ValidateOnStart();
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<Gemini>(c=>{c.Timeout=TimeSpan.FromSeconds(22);c.MaxResponseContentBufferSize=65536;}).ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false}).RedactLoggedHeaders(new[]{"x-goog-api-key"});
builder.Services.AddHttpClient<TravelData>(c=>{c.Timeout=TimeSpan.FromSeconds(6);c.MaxResponseContentBufferSize=65536;});
builder.Services.AddScoped<Concierge>();
builder.Services.AddScoped<HanaHistory>();
builder.Services.AddScoped<CalendarReader>();
builder.Services.AddScoped<ITransport,SmtpTransport>();
builder.Services.AddScoped<Delivery>();
builder.Services.AddHostedService<OutboxWorker>();
builder.Services.AddScoped<IMembershipService,MembershipService>();
builder.Services.AddScoped<IEmailService,QueuedEmailService>();
builder.Services.AddScoped<IMemberService,MemberService>();
builder.Services.AddScoped<INotificationService,NotificationService>();
builder.Services.AddScoped<ICatalogService,CatalogService>();
builder.Services.AddScoped<IEngagementService,EngagementService>();
builder.Services.AddScoped<IPortalSettingsService,PortalSettingsService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddScoped<IHouseService,HouseService>();
builder.Services.AddScoped<IAppUserService,AppUserService>();
builder.Services.AddScoped<IBookingService,BookingService>();
builder.Services.AddScoped<IPhaseOneQueryService,PhaseOneQueryService>();
builder.Services.AddScoped<IAccountService,AccountService>();
builder.Services.AddScoped<ICancellationService,CancellationService>();
builder.Services.AddScoped<IPasswordHasher<AppUser>,PasswordHasher<AppUser>>();
builder.Services.AddHostedService<BookingReconciliationWorker>();
builder.Services.AddLocalization(o=>o.ResourcesPath="Resources");
builder.Services.AddSingleton<Microsoft.Extensions.Options.IConfigureOptions<MvcOptions>,LocalizedBindingMessages>();
builder.Services.Configure<RequestLocalizationOptions>(o=>{
    var cultures=new[]{"tr-TR","en-US","ja-JP"}.Select(x=>new CultureInfo(x)).ToArray();
    o.DefaultRequestCulture=new RequestCulture("tr-TR");o.SupportedCultures=cultures;o.SupportedUICultures=cultures;
    o.RequestCultureProviders=[new CookieRequestCultureProvider(),new AcceptLanguageHeaderRequestCultureProvider()];
});
builder.Services.AddControllersWithViews(o=>{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    o.Filters.Add<OperationExceptionFilter>();
    o.Filters.Add<ActivityLogFilter>();
}).AddViewLocalization().AddDataAnnotationsLocalization(o=>o.DataAnnotationLocalizerProvider=(_,factory)=>factory.Create(typeof(SharedResource)));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o=>{
    o.LoginPath="/Account/Login";o.AccessDeniedPath="/Account/AccessDenied";o.Cookie.Name="KyoStays.Auth";
    o.Cookie.HttpOnly=true;o.Cookie.SameSite=SameSiteMode.Lax;
    o.Cookie.SecurePolicy=builder.Environment.IsDevelopment()?CookieSecurePolicy.SameAsRequest:CookieSecurePolicy.Always;
    o.ExpireTimeSpan=TimeSpan.FromHours(8);o.SlidingExpiration=false;
    o.Events.OnValidatePrincipal=async context=>{
        var id=context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var user=id==null?null:await context.HttpContext.RequestServices.GetRequiredService<IAccountService>().ValidateSessionAsync(id);
        var role=user?.Role=="Admin"?"Admin":"Customer";
        if(user==null||context.Principal?.FindFirstValue(ClaimTypes.Role)!=role||context.Principal?.FindFirstValue("security_stamp")!=user.SecurityStamp||user.RequiresEmailConfirmation&&!user.IsEmailConfirmed)context.RejectPrincipal();
    };
});
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(o=>{
    o.RejectionStatusCode=429;
    o.AddPolicy("hana",context=>RateLimitPartition.GetFixedWindowLimiter(context.User.FindFirstValue(ClaimTypes.NameIdentifier)??context.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=10,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("account",context=>RateLimitPartition.GetFixedWindowLimiter(context.User.FindFirstValue(ClaimTypes.NameIdentifier)??context.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=20,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("publicforms",context=>RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=15,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("login",context=>RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=8,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("booking",context=>RateLimitPartition.GetFixedWindowLimiter(context.User.FindFirstValue(ClaimTypes.NameIdentifier)??context.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=20,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.OnRejected=async(context,token)=>await context.HttpContext.Response.WriteAsync(context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>()["TooManyRequests"],token);
});
var app=builder.Build();
if(args.Contains("--seed-kyoto")){
    using var scope=app.Services.CreateScope();
    var db=scope.ServiceProvider.GetRequiredService<MongoContext>();
    db.EnsureWritable();
    await KyotoSeed.Run(db.Database,app.Environment.ContentRootPath);
    Console.WriteLine("Kyoto demo · "+db.Database.DatabaseNamespace.DatabaseName);
    return;
}
if(!app.Environment.IsDevelopment()){app.UseExceptionHandler("/Home/Error");app.UseHsts();}
app.UseStatusCodePagesWithReExecute("/Home/StatusCodePage","?statusCode={0}");
app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseRouting();
app.Use(async(context,next)=>{
    context.Response.Headers["X-Content-Type-Options"]="nosniff";
    context.Response.Headers["Referrer-Policy"]="no-referrer";
    if (context.Request.Query.ContainsKey("token")) context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["X-Frame-Options"]="SAMEORIGIN";
    if(context.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Authorization.IAuthorizeData>()!=null||context.Request.Path.StartsWithSegments("/Account")){
        context.Response.Headers["X-Robots-Tag"]="noindex, nofollow";context.Response.Headers.CacheControl="no-store";
    }
    await next();
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapStaticAssets();
app.MapControllerRoute(name:"default",pattern:"{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
app.Run();
public partial class Program { }



