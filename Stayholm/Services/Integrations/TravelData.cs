using Microsoft.Extensions.Caching.Memory;
using MongoDB.Driver;
using Microsoft.Extensions.Options;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Infrastructure;
using Stayholm.Settings;
using System.Text.Json;
namespace Stayholm.Services.Integrations;

public record Rate(string Quote,decimal RateValue,string Date);
public record Weather(string Time,double Temperature,double Rain,double Wind);
public class TravelData(HttpClient client,IMemoryCache cache)
{
    public const string WeatherUrl="https://api.open-meteo.com/v1/forecast?latitude=35.01&longitude=135.77&current=temperature_2m,precipitation,wind_speed_10m&timezone=Asia%2FTokyo";
    public const string RateUrl="https://api.frankfurter.dev/v2/rates?base=JPY&quotes=TRY,USD,EUR";
    async Task<T?> Read<T>(string url,int minutes,Func<JsonElement,T> parse) where T:class =>
        await cache.GetOrCreateAsync<T>(url,async e=>{
            e.AbsoluteExpirationRelativeToNow=TimeSpan.FromMinutes(minutes);
            try{using var json=JsonDocument.Parse(await client.GetStringAsync(url));return parse(json.RootElement);}
            catch(Exception ex) when(ex is HttpRequestException or TaskCanceledException or JsonException or FormatException or InvalidOperationException or KeyNotFoundException){
                e.AbsoluteExpirationRelativeToNow=TimeSpan.FromSeconds(45);return null!;
            }
        });
    public Task<Weather?> Forecast()=>Read(WeatherUrl,20,r=>{
        var c=r.GetProperty("current");return new Weather(c.GetProperty("time").GetString()!,c.GetProperty("temperature_2m").GetDouble(),c.GetProperty("precipitation").GetDouble(),c.GetProperty("wind_speed_10m").GetDouble());
    });
    public Task<Rate[]?> Rates()=>Read(RateUrl,120,r=>r.EnumerateArray().Where(x=>x.GetProperty("base").GetString()=="JPY").Select(x=>new Rate(x.GetProperty("quote").GetString()!,x.GetProperty("rate").GetDecimal(),x.GetProperty("date").GetString()!)).Where(x=>x.RateValue>0&&x.Quote is "USD" or "TRY" or "EUR").ToArray());
}
public class CalendarReader(MongoContext db,IOptions<ReservationOptions> options)
{
    public async Task<string[]> Occupied(string house){
        var row=await db.Collection<BookingCalendar>(options.Value.CalendarCollectionName).Find(x=>x.HouseId==house).FirstOrDefaultAsync();
        var today=BookingRules.TokyoToday;
        return Enumerable.Range(0,365).Select(n=>today.AddDays(n)).Where(d=>row?.Entries.Any(e=>(e.Reservation!=null?e.Reservation.Status!="Cancelled":e.Hold.ExpiresAtUtc>DateTime.UtcNow)&&e.Hold.CheckIn<=d&&e.Hold.CheckOut>d)==true).Select(x=>x.ToString("yyyy-MM-dd")).ToArray();
    }
}
