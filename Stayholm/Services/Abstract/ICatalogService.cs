using Stayholm.Dtos.CatalogDtos;
namespace Stayholm.Services.Abstract;
public interface ICatalogService
{
    Task<CatalogListDto> ListAsync(string module,int page=1,bool publishedOnly=false,string? query=null);
    Task<CatalogDto?> FindAsync(string module,string id,bool publishedOnly=false);
    Task SaveAsync(string module,CatalogDto dto);
    Task DeleteAsync(string module,string id,long version);
}

