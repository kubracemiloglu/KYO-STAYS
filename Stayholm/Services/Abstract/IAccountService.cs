using MYAcademy_AirbnbProject.Entities;
using Stayholm.Models;
namespace Stayholm.Services.Abstract;
public interface IAccountService
{
    Task<AppUser?> AuthenticateAsync(string email,string password);
    Task<AppUser?> ValidateSessionAsync(string id);
    Task SaveAsync(UserEditModel model);
}

