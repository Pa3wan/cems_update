using CEMS.Web.Models.Domain.Enums;
using CEMS.Web.Models.Domain.Interfaces;

namespace CEMS.Web.Models.Domain;

// Level 2 — abstract "Auth Model". Implements two interfaces alongside
// inheriting Person: this is C#'s equivalent of multiple inheritance,
// since C# only allows single class inheritance.
public abstract class AppUser : Person, IIdentifiable, IAuditable
{
    public string Email { get; protected set; } = string.Empty;
    public string PasswordHash { get; protected set; } = string.Empty;
    public UserRole Role { get; protected set; }
    public DateTime CreatedAt { get; protected set; } // satisfies IAuditable

    protected AppUser() { } // EF Core

    // protected: only Admin/Participant constructors can call this — outside
    // code can never construct a "bare" AppUser, enforcing the abstraction.
    protected AppUser(string fullName, string email, string passwordHash, UserRole role)
        : base(fullName)
    {
        Email = email;
        PasswordHash = passwordHash;
        Role = role;
        CreatedAt = DateTime.UtcNow;
    }
}