using System.ComponentModel.DataAnnotations;
namespace Stayholm.Dtos.HouseDtos
{
    public class UpdateHouseDto
    {
        [Required, RegularExpression("^[a-fA-F0-9]{24}$")]
        public string HouseId { get; set; } = string.Empty;

        [Required, StringLength(180)]

        public string Title { get; set; } = string.Empty;
        [Required, StringLength(10000)]
        public string Description { get; set; } = string.Empty;
        [Required, StringLength(100)]
        public string City { get; set; } = string.Empty;
        [Required, StringLength(100)]
        public string District { get; set; } = string.Empty;
        [Required, RegularExpression("^[a-fA-F0-9]{24}$")]
        public string CategoryId { get; set; } = string.Empty;
        [Range(typeof(decimal), "1", "100000000")]
        public decimal PricePerNight { get; set; }
        [Range(1, 50)]
        public int GuestCapacity { get; set; }
        [Range(0, 50)]
        public int BedroomCount { get; set; }
        [Range(0, 50)]
        public int BathroomCount { get; set; }
        [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
        public double Rating { get; set; }
        public int ReviewCount { get; set; }
        public List<string> Amenities { get; set; } = new();
        public List<string> ImageUrls { get; set; } = new();
        public bool IsFeatured { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
        public string PublicationStatus { get; set; } = "Published";
        public string? DistrictId { get; set; }
        public List<string> AmenityIds { get; set; } = new();
        public Dictionary<string, string> LocalizedTitles { get; set; } = new();
        public Dictionary<string, string> LocalizedDescriptions { get; set; } = new();
    }
}
