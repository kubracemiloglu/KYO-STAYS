using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Entities;
using Stayholm.Infrastructure;
using Xunit;
namespace Stayholm.Tests;
public sealed class PhaseTwoHttpTests : IAsyncLifetime
{
    private readonly string generatedPassword1 = PhaseTwoFixture.NewPassword();
    private readonly PhaseTwoFixture f=new();private Process? process;private HttpClient client=null!;
    private readonly List<string> logs=[];private string root="";
    public async Task InitializeAsync()
    {
        await f.InitializeAsync();
        root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../Stayholm"));
        var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();var port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();
        var start=new ProcessStartInfo("dotnet"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=root};
        start.ArgumentList.Add(Path.Combine(root,"bin","Debug","net9.0","Stayholm.dll"));start.ArgumentList.Add("--urls");start.ArgumentList.Add("http://127.0.0.1:"+port);
        start.Environment["Hana__FreeProjectConfirmed"]="false";
        start.Environment["Hana__ApiKey"]="";
        start.Environment["Smtp__Enabled"]="false";
        start.Environment["ASPNETCORE_ENVIRONMENT"]="Development";
        foreach(var p in typeof(Stayholm.Settings.DatabaseSettings).GetProperties())start.Environment["DatabaseSettingsKey__"+p.Name]=p.GetValue(f.Settings.Value)?.ToString();
        start.Environment["PhaseTwo__CollectionPrefix"]=f.Prefix;start.Environment["PhaseTwo__PublicBaseUrl"]="http://127.0.0.1:"+port;start.Environment["Reservation__CalendarCollectionName"]=f.ReservationOptions.Value.CalendarCollectionName;
        process=Process.Start(start)!;process.OutputDataReceived+=(_,e)=>{if(e.Data!=null)lock(logs)logs.Add(e.Data);};process.ErrorDataReceived+=(_,e)=>{if(e.Data!=null)lock(logs)logs.Add(e.Data);};process.BeginOutputReadLine();process.BeginErrorReadLine();
        client=Client(new Uri("http://127.0.0.1:"+port));
        for(var i=0;i<60;i++){try{if((await client.GetAsync("/Account/Login")).StatusCode==HttpStatusCode.OK)return;}catch(HttpRequestException){}await Task.Delay(100);}
        await DisposeAsync();throw new Exception("HTTP startup failed: "+string.Join("\n",logs.TakeLast(15)));
    }
    private static HttpClient Client(Uri address)=>new(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=address,Timeout=TimeSpan.FromSeconds(15)};
    public async Task DisposeAsync(){client?.Dispose();if(process!=null){if(!process.HasExited){process.Kill(true);await process.WaitForExitAsync();}process.Dispose();}await f.DisposeAsync();}
    private static string Token(string html)
    {
        var m=Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");Assert.True(m.Success,"Antiforgery token missing");return WebUtility.HtmlDecode(m.Groups[1].Value);
    }
    private async Task<string> Get(string path,HttpClient? other=null)
    {
        var response=await (other??client).GetAsync(path);var html=await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode==HttpStatusCode.OK,path+" => "+response.StatusCode+" "+Regex.Replace(html,"<[^>]+>"," ").Trim()[..Math.Min(500,Regex.Replace(html,"<[^>]+>"," ").Trim().Length)]);return html;
    }
    private static async Task<HttpResponseMessage> Post(HttpClient c,string path,string html,params(string,string)[] fields)=>await c.PostAsync(path,new FormUrlEncodedContent(fields.Select(x=>new KeyValuePair<string,string>(x.Item1,x.Item2)).Append(new("__RequestVerificationToken",Token(html)))));
    private async Task Login(string email,string password,HttpClient? other=null)
    {
        var c=other??client;var page=await Get("/Account/Login",c);var r=await Post(c,"/Account/Login",page,("Email",email),("Password",password));Assert.Equal(HttpStatusCode.Redirect,r.StatusCode);
    }
    [Fact]public async Task MemberPagesOwnershipOverpostingAndAllSessionRevocationWork()
    {
        await Login(f.Owner+"@example.invalid",PhaseTwoFixture.Password);
        using var second=Client(client.BaseAddress!);await Login(f.Owner+"@example.invalid",PhaseTwoFixture.Password,second);
        foreach(var page in new[]{"","/Trips","/Favorites","/Comparison","/Reviews","/Cancellations","/Notifications","/Profile","/Preferences","/Security","/ChangeEmail"})await Get("/Member"+page);
        var forbidden=await client.GetAsync("/Catalog?module=faq");Assert.Equal(HttpStatusCode.Redirect,forbidden.StatusCode);Assert.Contains("AccessDenied",forbidden.Headers.Location!.ToString());
        var profile=await Get("/Member/Profile");var saved=await Post(client,"/Member/Profile",profile,("Name","Updated owner"),("Surname","Member"),("Role","Admin"),("AppUserId",f.Other));Assert.Equal(HttpStatusCode.Redirect,saved.StatusCode);
        Assert.Equal("Customer",(await f.Accounts.ValidateSessionAsync(f.Owner))!.Role);Assert.Equal("Other",(await f.Membership.ProfileAsync(f.Other)).Name);
        var detail=await Get("/Explore/Details/"+f.House);saved=await Post(client,"/Member/Favorite",detail,("houseId",f.House),("add","true"));Assert.Equal(HttpStatusCode.Redirect,saved.StatusCode);Assert.Contains("Test stay",await Get("/Member/Favorites"));
        await f.Notifications.PublishAsync("private",f.Other,"BookingNotification","/Member/Trips","Pending");
        var privateNote=(await f.Notifications.ListAsync(f.Other)).Single();var notes=await Get("/Member/Notifications");
        var denied=await Post(client,"/Member/ReadNotification",notes,("id",privateNote.NotificationId));Assert.Equal(HttpStatusCode.NotFound,denied.StatusCode);
        var security=await Get("/Member/Security");saved=await Post(client,"/Member/Security",security,("CurrentPassword",PhaseTwoFixture.Password),("Password",generatedPassword1),("ConfirmPassword",generatedPassword1));Assert.Equal(HttpStatusCode.OK,saved.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect,(await second.GetAsync("/Member")).StatusCode);
    }
    [Fact]public async Task RegistrationTokenFormsAdminModulesAndPublicContentWork()
    {
        var form=await Get("/Account/Register");var response=await Post(client,"/Account/Register",form,("Name","Registered"),("Surname","Customer"),("Email","registered@example.invalid"),("Password",PhaseTwoFixture.Password),("ConfirmPassword",PhaseTwoFixture.Password),("Role","Admin"),("IsEmailConfirmed","true"));Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        var user=await f.Db.Collection<AppUser>(f.Settings.Value.AppUserCollectionName).Find(x=>x.Email=="registered@example.invalid").FirstAsync();Assert.Equal("Customer",user.Role);Assert.False(user.IsEmailConfirmed);
        var raw=MemberSecurity.NewToken();await f.Db.Collection<AppUser>(f.Settings.Value.AppUserCollectionName).UpdateOneAsync(x=>x.AppUserId==user.AppUserId,Builders<AppUser>.Update.Set(x=>x.VerificationToken,new AccountToken{Hash=MemberSecurity.Hash(raw),Stamp=user.SecurityStamp,ExpiresUtc=DateTime.UtcNow.AddMinutes(5)}));
        var tokenPage=await Get("/Account/ConfirmEmail?userId="+user.AppUserId+"&token="+raw);
        Assert.False((await f.Db.Collection<AppUser>(f.Settings.Value.AppUserCollectionName).Find(x=>x.AppUserId==user.AppUserId).FirstAsync()).IsEmailConfirmed);
        response=await Post(client,"/Account/ConfirmEmail",tokenPage,("UserId",user.AppUserId),("Token",raw));Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        response=await Post(client,"/Account/ConfirmEmail",tokenPage,("UserId",user.AppUserId),("Token",raw));Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
        var request=await Get("/Account/ForgotPassword");response=await Post(client,"/Account/ForgotPassword",request,("Email","missing@example.invalid"));Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        await f.Db.Collection<AppUser>(f.Settings.Value.AppUserCollectionName).UpdateOneAsync(x=>x.AppUserId==f.Other,Builders<AppUser>.Update.Set(x=>x.Role,"Admin"));await Login(f.Other+"@example.invalid",PhaseTwoFixture.Password);
        foreach(var module in new[]{"districts","amenities","attractions","guides","faq","settings","content"}){await Get("/Catalog?module="+module);await Get("/Catalog/Edit?module="+module);}
        foreach(var module in new[]{"contact","newsletter","activity","outbox","notifications"})await Get("/Engagement?module="+module);
        var editor=await Get("/Catalog/Edit?module=faq");response=await Post(client,"/Catalog/Edit",editor,("module","faq"),("Item.Title","A real FAQ question"),("Item.Body","An answer stored in MongoDB"),("Item.IsActive","true"),("Item.Titles[ja-JP]","よくある質問"));Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        Assert.Contains("A real FAQ question",await Get("/Pages?module=faq"));
        var contact=await Get("/Pages/Contact");response=await Post(client,"/Pages/Contact",contact,("Name","Sender"),("Email","sender@example.invalid"),("Subject","Test subject"),("Message","<script>alert('test')</script>"));Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        var admin=await Get("/Engagement?module=contact");Assert.Contains("&lt;script&gt;",admin);Assert.DoesNotContain("<script>alert('test')</script>",admin);
        var outbox=await Get("/Engagement?module=outbox");Assert.DoesNotContain("ProtectedPayload",outbox);Assert.DoesNotContain(user.VerificationToken!.Hash,outbox);
        var mailForm=await Get("/Pages/Newsletter");response=await Post(client,"/Pages/Newsletter",mailForm,("Email","reader@example.invalid"),("Consent","true"));Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        var subscribers=await Get("/Engagement?module=newsletter");Assert.Contains("reader@example.invalid",subscribers);Assert.DoesNotContain("ConfirmHash",subscribers);
    }
    [Fact]public async Task RoleChangesAndDeactivationInvalidateExistingCookies()
    {
        await Login(f.Owner+"@example.invalid",PhaseTwoFixture.Password);await Get("/Member");
        await f.Db.Collection<AppUser>(f.Settings.Value.AppUserCollectionName).UpdateOneAsync(x=>x.AppUserId==f.Owner,Builders<AppUser>.Update.Set(x=>x.Role,"Admin"));
        Assert.Equal(HttpStatusCode.Redirect,(await client.GetAsync("/Member")).StatusCode);
        await Login(f.Owner+"@example.invalid",PhaseTwoFixture.Password);await Get("/Dashboard");
        await f.Db.Collection<AppUser>(f.Settings.Value.AppUserCollectionName).UpdateOneAsync(x=>x.AppUserId==f.Owner,Builders<AppUser>.Update.Set(x=>x.IsActive,false));
        Assert.Equal(HttpStatusCode.Redirect,(await client.GetAsync("/Dashboard")).StatusCode);
    }
}

