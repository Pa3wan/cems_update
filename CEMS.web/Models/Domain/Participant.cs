using CEMS.Web.Models.Domain.Enums;

namespace CEMS.Web.Models.Domain;

public class Participant : AppUser
{
    public string PhoneNumber { get; protected set; } = string.Empty;
    public ICollection<Registration> Registrations { get; set; } = new List<Registration>();

    private Participant() { } // EF Core

    public Participant(string fullName, string email, string passwordHash, string phoneNumber)
        : base(fullName, email, passwordHash, UserRole.User)
    {
        PhoneNumber = phoneNumber;
    }

    public override string GetDashboardSummary()
        => $"Participant {FullName} — {Registrations.Count} registration(s).";
}