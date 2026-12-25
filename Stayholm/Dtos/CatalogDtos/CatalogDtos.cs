using System.ComponentModel.DataAnnotations;
namespace Stayholm.Dtos.CatalogDtos;
public sealed class CatalogDto
{
    [RegularExpression("^[a-fA-F0-9]{24}$")] public string? Id { get; set; }
    [Required,StringLength(180)] public string Title { get; set; } = "";
    [StringLength(20000)] public string Body { get; set; } = "";
    public Dictionary<string,string> Titles { get; set; } = [];
    public Dictionary<string,string> Bodies { get; set; } = [];
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    [StringLength(2048)] public string? ImageUrl { get; set; }
    [StringLength(60)] public string Kind { get; set; } = "";
    [RegularExpression("^[a-fA-F0-9]{24}$")] public string? DistrictId { get; set; }
    [RegularExpression("^[a-fA-F0-9]{24}$")] public string? ParentDistrictId { get; set; }
    public List<string> WardIds { get; set; } = [];
    [Range(-90,90)] public double? Latitude { get; set; }
    [Range(-180,180)] public double? Longitude { get; set; }
    [RegularExpression("^[A-Za-z][A-Za-z0-9_-]{0,59}$")] public string? Key { get; set; }
    [StringLength(2000)] public string? Value { get; set; }
    public long Version { get; set; }
}
public sealed record CatalogModule(string Slug,string Collection,string Label,bool Body,bool District,bool Coordinates,bool Key);
public sealed class CatalogListDto
{
    public CatalogModule Module { get; set; } = null!;
    public List<CatalogDto> Items { get; set; } = [];
    public int Page { get; set; } = 1;
    public bool HasNext { get; set; }
}
public sealed class CatalogEditDto
{
    public CatalogModule Module { get; set; } = null!;
    public CatalogDto Item { get; set; } = new();
    public List<CatalogDto> Districts { get; set; } = [];
}

