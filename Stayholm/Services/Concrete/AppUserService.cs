using AutoMapper;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.AppUserDtos;
using Stayholm.Infrastructure;
using Stayholm.Models;
using Stayholm.Services.Abstract;
namespace Stayholm.Services.Concrete;
public class AppUserService(MongoContext db,IMapper mapper,IAccountService accounts) : IAppUserService
{
    public Task CreateAppUserAsync(CreateAppUserDto dto) => accounts.SaveAsync(new UserEditModel{Name=dto.Name,Surname=dto.Surname,Email=dto.Email,Password=dto.Password,Role="Customer",IsActive=true});
    public async Task DeleteAppUserAsync(string id)
    {
        var user=await GetAppUserByIdAsync(id)??throw new DomainException("NotFound");
        await accounts.SaveAsync(new UserEditModel{AppUserId=id,Name=user.Name,Surname=user.Surname,Email=user.Email,Role=user.Role??"Customer",IsActive=false});
    }
    private IMongoCollection<AppUser> Users=>db.Collection<AppUser>(db.Settings.AppUserCollectionName);
    private static System.Linq.Expressions.Expression<Func<AppUser,AppUser>> SafeProjection=>x=>new AppUser{
        AppUserId=x.AppUserId,Name=x.Name,Surname=x.Surname,Email=x.Email,Role=x.Role,IsActive=x.IsActive,IsEmailConfirmed=x.IsEmailConfirmed,
        ProfileImageUrl=x.ProfileImageUrl,PhoneNumber=x.PhoneNumber,City=x.City,Country=x.Country,CreatedDate=x.CreatedDate,LastLoginDate=x.LastLoginDate};
    public async Task<List<ResultAppUserDto>> GetAllAppUsersAsync()=>mapper.Map<List<ResultAppUserDto>>(await Users.Find(FilterDefinition<AppUser>.Empty).Project(SafeProjection).ToListAsync());
    public async Task<GetByIdAppUserDto> GetAppUserByIdAsync(string id)=>mapper.Map<GetByIdAppUserDto>(await Users.Find(x=>x.AppUserId==id).Project(SafeProjection).FirstOrDefaultAsync());
    public Task UpdateAppUserAsync(UpdateAppUserDto dto)=>accounts.SaveAsync(new UserEditModel{AppUserId=dto.AppUserId,Name=dto.Name,Surname=dto.Surname,Email=dto.Email,Password=dto.Password,Role=dto.Role??"Customer",IsActive=dto.IsActive});
}

