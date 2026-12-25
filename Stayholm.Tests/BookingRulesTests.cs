using Stayholm.Infrastructure;
using Xunit;
namespace Stayholm.Tests;
public class BookingRulesTests
{
    private static DateTime Day(int day)=>new(2030,4,day);
    [Theory][InlineData(1,3,3,5,false)][InlineData(3,5,1,3,false)][InlineData(1,4,2,3,true)][InlineData(2,3,1,4,true)][InlineData(1,3,1,3,true)]
    public void HalfOpenIntervals(int a,int b,int c,int d,bool expected)=>Assert.Equal(expected,BookingRules.Overlaps(Day(a),Day(b),Day(c),Day(d)));
    [Fact]public void ServerPriceUsesNightsAndCapacity()=>Assert.Equal(36000m,BookingRules.Calculate(Day(2),Day(5),2,4,12000m,Day(1)));
    [Theory][InlineData(1,1,1,2,100)][InlineData(3,2,1,2,100)][InlineData(2,3,0,2,100)][InlineData(2,3,3,2,100)][InlineData(2,3,1,2,0)][InlineData(2,3,1,2,10.5)]
    public void InvalidInputsFail(int start,int end,int guests,int capacity,decimal price)=>Assert.Throws<DomainException>(()=>BookingRules.Calculate(Day(start),Day(end),guests,capacity,price,Day(1)));
    [Theory][InlineData("Pending","Confirmed",true)][InlineData("Pending","Cancelled",true)][InlineData("Confirmed","Completed",true)][InlineData("Cancelled","Confirmed",false)][InlineData("Completed","Pending",false)]
    public void StateTransitions(string from,string to,bool expected)=>Assert.Equal(expected,BookingRules.CanTransition(from,to));
    [Theory][InlineData(8,10000)][InlineData(7,10000)][InlineData(6,5000)][InlineData(0,0)]
    public void DemoRefund(int days,decimal expected)=>Assert.Equal(expected,BookingRules.Refund(10000,Day(1).AddDays(days),Day(1)));
    [Fact]public void SafeReadDtosNeverContainHash()
    {
        Assert.Null(typeof(Stayholm.Dtos.AppUserDtos.ResultAppUserDto).GetProperty("PasswordHash"));
        Assert.Null(typeof(Stayholm.Dtos.AppUserDtos.GetByIdAppUserDto).GetProperty("PasswordHash"));
    }
    [Theory][InlineData("javascript:alert(1)",false)][InlineData("//external.example/image",false)][InlineData("/images/local.svg",true)][InlineData("https://example.com/image.webp",true)]
    public void ImageSchemesAreRestricted(string url,bool expected)=>Assert.Equal(expected,SafeImage.IsAllowed(url));
}

