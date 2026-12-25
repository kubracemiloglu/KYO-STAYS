using System.ComponentModel.DataAnnotations;
namespace Stayholm.Dtos.CategoryDtos
{
    public class CreateCategoryDto
    {
        [Required, StringLength(120)]
        public string CategoryName { get; set; } = string.Empty;
        [Required, StringLength(100)]
        public string CategoryIcon { get; set; } = string.Empty;

        public bool IsActive { get; set; }
        public string? ImageUrl { get; set; }
        public int SortOrder { get; set; }
        public Dictionary<string, string> LocalizedNames { get; set; } = new();
    }
}
