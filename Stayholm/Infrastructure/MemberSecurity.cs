using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using MongoDB.Bson;
namespace Stayholm.Infrastructure;
public static class MemberSecurity
{
    public static string NewToken()=>WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
    public static string Stamp()=>Guid.NewGuid().ToString("N");
    public static string Hash(string token)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    public static void Id(string value){if(!ObjectId.TryParse(value,out _))throw new DomainException("NotFound");}
    public static void Validate(object model)
    {
        if(!Validator.TryValidateObject(model,new ValidationContext(model),new List<ValidationResult>(),true))throw new DomainException("InvalidForm");
    }
    public static string Email(string email)
    {
        var value=email.Trim().ToLowerInvariant();if(value.Length>254||!new EmailAddressAttribute().IsValid(value))throw new DomainException("InvalidForm");return value;
    }
    public static bool ValidToken(string token)=>token!=null&&System.Text.RegularExpressions.Regex.IsMatch(token,"^[A-Za-z0-9_-]{43}$");
}

