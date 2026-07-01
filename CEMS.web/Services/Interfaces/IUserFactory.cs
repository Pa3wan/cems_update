using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;

namespace CEMS.Web.Services.Factories;

public interface IUserFactory
{
    AppUser CreateUser(string fullName, string email, string plainTextPassword, UserRole role, string phoneNumber = "");
}