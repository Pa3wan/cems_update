using CEMS.Web.Models.Domain.Enums;

namespace CEMS.Web.Models.Domain;

// Level 3 — concrete class, single inheritance from AppUser
public class Admin : AppUser
{
    public ICollection<Event> OrganizedEvents { get; set; } = new List<Event>();

    private Admin() { } // EF Core

    public Admin(string fullName, string email, string passwordHash)
        : base(fullName, email, passwordHash, UserRole.Admin)
    {
    }

    public override string GetDashboardSummary()
        => $"Admin {FullName} — organizing {OrganizedEvents.Count} event(s).";
}