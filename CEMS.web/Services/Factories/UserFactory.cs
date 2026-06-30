using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;

namespace CEMS.Web.Services.Factories;

/// <summary>
/// Factory pattern (PRD Section 8 — Creational).
/// Centralises the creation of Admin and Participant objects so no other
/// class needs to know which concrete type to instantiate or how to hash
/// the password — they just call CreateUser() with a role.
/// </summary>
public interface IUserFactory
{
    AppUser CreateUser(string fullName, string email, string plainTextPassword, UserRole role, string phoneNumber = "");
}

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