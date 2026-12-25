using System.ComponentModel.DataAnnotations;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.CategoryDtos;
using Stayholm.Dtos.HouseDtos;
namespace Stayholm.Models;
public sealed class LoginModel
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
}
public sealed class HouseSearchModel : IValidatableObject
{
    [StringLength(120)] public string? Query { get; set; }
    [RegularExpression("^[a-fA-F0-9]{24}$")] public string? CategoryId { get; set; }
    [Range(0, 100000000)] public decimal? MinPrice { get; set; }
    [Range(0, 100000000)] public decimal? MaxPrice { get; set; }
    [Range(1, 50)] public int? Guests { get; set; }
    [StringLength(120)] public string? District { get; set; }
    public DateTime? CheckIn { get; set; }
    public DateTime? CheckOut { get; set; }
    [Range(1, 100000)] public int Page { get; set; } = 1;
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        var text=context.GetService(typeof(Microsoft.Extensions.Localization.IStringLocalizer<SharedResource>)) as Microsoft.Extensions.Localization.IStringLocalizer<SharedResource>;
        if (MinPrice > MaxPrice) yield return new ValidationResult(text?["InvalidPrice"].Value??"InvalidPrice");
        if (CheckIn.HasValue != CheckOut.HasValue || (CheckIn.HasValue && CheckOut.HasValue && (CheckOut.Value.Date <= CheckIn.Value.Date || CheckIn.Value.Date < Stayholm.Infrastructure.BookingRules.TokyoToday))) yield return new ValidationResult(text?["InvalidDates"].Value??"InvalidDates");
    }
}
public sealed class HouseListModel
{
    public HouseSearchModel Search { get; set; } = new();
    public List<ResultHouseDto> Houses { get; set; } = [];
    public List<ResultCategoryDto> Categories { get; set; } = [];
    public long Total { get; set; }
    public int PageSize { get; set; } = 12;
}
public sealed class HouseDetailModel
{
    public GetByIdHouseDto House { get; set; } = new();
    public string CategoryName { get; set; } = "";
    public List<Stayholm.Dtos.ReviewDtos.ResultReviewDto> Reviews { get; set; } = [];
}
public sealed class UserEditModel
{
    [RegularExpression("^[a-fA-F0-9]{24}$")] public string? AppUserId { get; set; }
    [Required, StringLength(80)] public string Name { get; set; } = "";
    [Required, StringLength(80)] public string Surname { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [StringLength(128, MinimumLength = 12), DataType(DataType.Password)] public string? Password { get; set; }
    [Required, RegularExpression("^(Admin|Customer)$")] public string Role { get; set; } = "Customer";
    public bool IsActive { get; set; } = true;
}
public sealed class DashboardModel
{
    public long Houses { get; set; }
    public long Users { get; set; }
    public long Reservations { get; set; }
    public long Pending { get; set; }
    public decimal ReservationAmount { get; set; }
    public double AverageRating { get; set; }
    public double Occupancy { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public List<MonthlyMetric> Monthly { get; set; } = [];
    public Dictionary<string,int> StatusCounts { get; set; } = [];
    public List<NamedMetric> PopularHouses { get; set; } = [];
    public List<NamedMetric> PopularDistricts { get; set; } = [];
    public List<Stayholm.Dtos.ReservationDtos.ResultReservationDto> Recent { get; set; } = [];
    public List<ActivityLog> Activities { get; set; } = [];
}
public sealed record MonthlyMetric(string Month, int Count, decimal Amount);
public sealed record NamedMetric(string Name, int Count);

