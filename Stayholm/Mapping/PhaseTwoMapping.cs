using AutoMapper;
using Stayholm.Dtos.CatalogDtos;
using Stayholm.Entities;
namespace Stayholm.Mapping;
public sealed class PhaseTwoMapping : Profile
{
    public PhaseTwoMapping()
    {
        CreateMap<District,CatalogDto>().ReverseMap();CreateMap<Amenity,CatalogDto>().ReverseMap();CreateMap<Attraction,CatalogDto>().ReverseMap();
        CreateMap<TravelGuide,CatalogDto>().ReverseMap();CreateMap<FAQ,CatalogDto>().ReverseMap();CreateMap<SiteSetting,CatalogDto>().ReverseMap();CreateMap<SiteContent,CatalogDto>().ReverseMap();
    }
}

