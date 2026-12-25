using System.ComponentModel.DataAnnotations;
namespace Stayholm.Dtos.ReviewDtos
{
    public class UpdateReviewDto
    {
        public string ReviewId { get; set; } = string.Empty;

        [Required, RegularExpression("^[a-fA-F0-9]{24}$")]

        public string HouseId { get; set; } = string.Empty;
        [Required, RegularExpression("^[a-fA-F0-9]{24}$")]
        public string AppUserId { get; set; } = string.Empty;
        [Required, RegularExpression("^[a-fA-F0-9]{24}$")]
        public string ReservationId { get; set; } = string.Empty;
        [Required, StringLength(1000, MinimumLength = 10)]
        public string Comment { get; set; } = string.Empty;
        [Range(1, 5)]
        public int Rating { get; set; }
        public DateTime CreatedDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
