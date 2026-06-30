namespace CEMS.Web.Models.Domain;

/// <summary>
/// Non-persisted, in-memory only — PRD Section 5.12.
/// Exists solely to give RegistrationAuditObserver something to populate.
/// Never added to DbContext or any DbSet.
/// </summary>
public class AuditLogEntry
{
    public int Id { get; private set; }
    public string Action { get; private set; }
    public string Detail { get; private set; }
    public DateTime Timestamp { get; private set; }

    private static int _nextId = 1;

    public AuditLogEntry(string action, string detail)
    {
        Id = _nextId++;
        Action = action;
        Detail = detail;
        Timestamp = DateTime.UtcNow;
    }
}