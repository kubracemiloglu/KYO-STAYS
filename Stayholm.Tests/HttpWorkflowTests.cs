using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Infrastructure;
using Stayholm.Models;
using Stayholm.Services.Concrete;
using Stayholm.Settings;
using Xunit;
namespace Stayholm.Tests;
public sealed class HttpWorkflowTests : IAsyncLifetime
{
    private readonly string prefix="http_"+Guid.NewGuid().ToString("N")+"_";
    private readonly string password=PhaseTwoFixture.NewPassword();
    private MongoContext db=null!;private Process process=null!;private HttpClient client=null!;
    private readonly List<string> log=[];
    public async Task InitializeAsync()
    {
        var settings=new DatabaseSettings{ConnectionString="mongodb://localhost:27017",DatabaseName="StayholmTestDb",CategoryCollectionName=prefix+"Categories",HouseCollectionName=prefix+"Houses",AppUserCollectionName=prefix+"Users",ReviewCollectionName=prefix+"Reviews",ReservationCollectionName=prefix+"Reservations",CancellationCollectionName=prefix+"Cancellations",RefundCollectionName=prefix+"Refunds",ActivityLogCollectionName=prefix+"Activities"};
        db=new MongoContext(Options.Create(settings));
        await new AccountService(db,new PasswordHasher<AppUser>()).SaveAsync(new UserEditModel{Name="HTTP",Surname="Admin",Email="admin@"+prefix+"example.invalid",Password=password,Role="Admin",IsActive=true});
        var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();var port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();
        var contentRoot=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../Stayholm"));
        var dll=Path.Combine(contentRoot,"bin","Debug","net9.0","Stayholm.dll");
        var info=new ProcessStartInfo("dotnet"){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=contentRoot};
        info.ArgumentList.Add(dll);info.ArgumentList.Add("--urls");info.ArgumentList.Add("http://127.0.0.1:"+port);
        info.Environment["Hana__FreeProjectConfirmed"]="false";
        info.Environment["Hana__ApiKey"]="";
        info.Environment["Smtp__Enabled"]="false";
        info.Environment["ASPNETCORE_ENVIRONMENT"]="Development";
        foreach(var p in typeof(DatabaseSettings).GetProperties())info.Environment["DatabaseSettingsKey__"+p.Name]=p.GetValue(settings)?.ToString();
        info.Environment["Reservation__CalendarCollectionName"]=prefix+"Calendars";
        info.Environment["PhaseTwo__CollectionPrefix"]=prefix;
        process=Process.Start(info)!;
        process.OutputDataReceived+=(_,e)=>{if(e.Data!=null)lock(log)log.Add(e.Data);};process.ErrorDataReceived+=(_,e)=>{if(e.Data!=null)lock(log)log.Add(e.Data);};process.BeginOutputReadLine();process.BeginErrorReadLine();
        client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:"+port),Timeout=TimeSpan.FromSeconds(15)};
        for(var i=0;i<60;i++){try{var response=await client.GetAsync("/Account/Login");if(response.StatusCode==HttpStatusCode.OK)return;}catch(HttpRequestException){}await Task.Delay(150);}
        var artifact=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../artifacts/http-server.log"));
        await File.WriteAllLinesAsync(artifact,log);
        await DisposeAsync();
        throw new Exception("HTTP server did not become ready; see artifacts/http-server.log: "+string.Join("\n",log.Take(25)));
    }
    public async Task DisposeAsync()
    {
        client?.Dispose();if(process!=null&&!process.HasExited){process.Kill(true);await process.WaitForExitAsync();}process?.Dispose();
        if(db?.Settings.DatabaseName=="StayholmTestDb"){using var names=await db.Database.ListCollectionNamesAsync();foreach(var name in await names.ToListAsync())if(name.StartsWith(prefix,StringComparison.Ordinal))await db.Database.DropCollectionAsync(name);}
    }
    private static string Token(string html)
    {
        var match=Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");Assert.True(match.Success,"Antiforgery token missing");return WebUtility.HtmlDecode(match.Groups[1].Value);
    }
    private async Task<string> Get(string path){var response=await client.GetAsync(path);var body=await response.Content.ReadAsStringAsync();Assert.True(response.StatusCode==HttpStatusCode.OK,path+": "+response.StatusCode+" "+Regex.Replace(body,"<[^>]+>"," ").Trim()[..Math.Min(350,Regex.Replace(body,"<[^>]+>"," ").Trim().Length)]);return body;}
    private async Task<HttpResponseMessage> Post(string path,string source,params(string,string)[] values)
    {
        var fields=values.Select(x=>new KeyValuePair<string,string>(x.Item1,x.Item2)).Append(new("__RequestVerificationToken",Token(source)));
        return await client.PostAsync(path,new FormUrlEncodedContent(fields));
    }
    private async Task Login()
    {
        var login=await Get("/Account/Login");var response=await Post("/Account/Login",login,("Email","admin@"+prefix+"example.invalid"),("Password",password));
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
    }
    [Fact]public async Task AuthorizationCsrfLocalizationAndAdminCrudWorkOverHttp()
    {
        Assert.Equal(HttpStatusCode.Redirect,(await client.GetAsync("/Dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PostAsync("/Account/Login",new FormUrlEncodedContent(new Dictionary<string,string>()))).StatusCode);
        var login=await Get("/Account/Login");
        var culture=await Post("/Culture/Set",login,("culture","ja-JP"),("returnUrl","/Account/Login"));Assert.Equal(HttpStatusCode.Redirect,culture.StatusCode);
        Assert.Contains("ログイン",WebUtility.HtmlDecode(await Get("/Account/Login")));
        Assert.Contains("有効な整数",WebUtility.HtmlDecode(await Get("/Explore?MinPrice=10000&MaxPrice=100")));
        await Login();
        foreach(var route in new[]{"/Dashboard","/Category/CategoryList","/House/HouseList","/AppUser/AppUserList","/Review/ReviewList","/Reservation/ReservationList","/Cancellation"})await Get(route);
        var create=await Get("/Category/CreateCategory");var response=await Post("/Category/CreateCategory",create,("CategoryName","HTTP category"),("CategoryIcon","i-home"),("IsActive","true"),("LocalizedNames[ja-JP]","テストカテゴリー"));
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        var category=await db.Collection<Stayholm.Entities.Category>(db.Settings.CategoryCollectionName).Find(x=>x.CategoryName=="HTTP category").FirstAsync();
        var edit=await Get("/Category/UpdateCategory/"+category.CategoryId);
        response=await Post("/Category/UpdateCategory",edit,("CategoryId",category.CategoryId),("CategoryName","HTTP category edited"),("CategoryIcon","i-home"),("IsActive","true"));
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        var houseForm=await Get("/House/CreateHouse");
        response=await Post("/House/CreateHouse",houseForm,("Title","HTTP stay"),("Description","HTTP test stay description"),("CategoryId",category.CategoryId),("City","Kyoto"),("District","Gion"),("PricePerNight","12000"),("GuestCapacity","4"),("BedroomCount","2"),("BathroomCount","1"),("IsActive","true"),("PublicationStatus","Published"));
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        var house=await db.Collection<House>(db.Settings.HouseCollectionName).Find(x=>x.Title=="HTTP stay").FirstAsync();
        await Get("/Explore/Details/"+house.HouseId);
        Assert.Contains("HTTP stay",await Get("/Explore?MinPrice=10000&MaxPrice=13000&Guests=2"));
        Assert.DoesNotContain("HTTP stay",await Get("/Explore?Guests=5"));
        var userForm=await Get("/AppUser/CreateAppUser");response=await Post("/AppUser/Save",userForm,("Name","Customer"),("Surname","Test"),("Email","customer@"+prefix+"example.invalid"),("Password",password),("Role","Customer"),("IsActive","true"));Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        var customer=await db.Collection<AppUser>(db.Settings.AppUserCollectionName).Find(x=>x.Name=="Customer").FirstAsync();
        var userPage=await Get("/AppUser/Details/"+customer.AppUserId);Assert.DoesNotContain(customer.PasswordHash,userPage);
        var reservationForm=await Get("/Reservation/CreateReservation");
        response=await Post("/Reservation/CreateReservation",reservationForm,("HouseId",house.HouseId),("AppUserId",customer.AppUserId),("CheckInDate",BookingRules.TokyoToday.AddDays(10).ToString("yyyy-MM-dd")),("CheckOutDate",BookingRules.TokyoToday.AddDays(12).ToString("yyyy-MM-dd")),("GuestCount","2"),("TotalPrice","1"),("Status","Completed"));
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        var reservation=await db.Collection<Reservation>(db.Settings.ReservationCollectionName).Find(x=>x.HouseId==house.HouseId).FirstAsync();Assert.Equal(24000,reservation.TotalPrice);Assert.Equal("Pending",reservation.Status);
        var listing=await Get("/Reservation/ReservationList");Assert.Contains("Customer Test",listing);Assert.Contains("HTTP stay",listing);
        response=await Post("/Reservation/UpdateStatus",listing,("id",reservation.ReservationId),("status","Confirmed"));Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync("/Explore/Details/not-an-object-id")).StatusCode);
        var cancelPage=await Get("/Cancellation");response=await Post("/Cancellation/Request",cancelPage,("id",reservation.ReservationId),("reason","HTTP cancellation test"));Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        cancelPage=await Get("/Cancellation");response=await Post("/Cancellation/Decide",cancelPage,("id",reservation.ReservationId),("approve","true"));Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        Assert.Equal("Cancelled",(await db.Collection<Reservation>(db.Settings.ReservationCollectionName).Find(x=>x.ReservationId==reservation.ReservationId).FirstAsync()).Status);
        await Get("/Dashboard");
        var categoryList=await Get("/Category/CategoryList");response=await Post("/Category/DeleteCategory",categoryList,("id",category.CategoryId));Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
        var logout=await Post("/Account/Logout",categoryList);Assert.Equal(HttpStatusCode.Redirect,logout.StatusCode);
        var loginAgain=await Get("/Account/Login");response=await Post("/Account/Login",loginAgain,("Email",customer.Email),("Password",password));Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        var denied=await client.GetAsync("/Dashboard");Assert.Equal(HttpStatusCode.Redirect,denied.StatusCode);Assert.Contains("AccessDenied",denied.Headers.Location!.ToString());
        foreach(var language in new[]{("tr-TR","Giriş yap"),("en-US","Sign in"),("ja-JP","ログイン")}){
            var page=await Get("/Explore");await Post("/Culture/Set",page,("culture",language.Item1),("returnUrl","/Account/Login"));Assert.Contains(language.Item2,WebUtility.HtmlDecode(await Get("/Account/Login")));
        }
    }
}

