using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;

namespace CEMS.Web.Services.Factories;

/// <summary>
/// Factory pattern implementation (PRD Section 8 — Creational).
/// </summary>
public class UserFactory : IUserFactory
{
    public AppUser CreateUser(string fullName, string email, string plainTextPassword, UserRole role, string phoneNumber = "")
    {
        string passwordHash = BCrypt.Net.BCrypt.HashPassword(plainTextPassword);

        return role switch
        {
            UserRole.Admin => new Admin(fullName, email, passwordHash),
            UserRole.User => new Participant(fullName, email, passwordHash, phoneNumber),
            _ => throw new ArgumentOutOfRangeException(nameof(role),
                                 $"Unknown role: {role}")
        };
    }
}