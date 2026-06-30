using CEMS.Web.Models.Domain;

namespace CEMS.Web.Services.Stores;

/// <summary>
/// Singleton in-memory store for audit log entries — PRD Section 8.5.
/// Registered as Singleton so entries survive across requests.
/// </summary>
public interface IAuditLogStore
{
    void Add(AuditLogEntry entry);
    IReadOnlyList<AuditLogEntry> GetAll();
}

public class AuditLogStore : IAuditLogStore
{
    private readonly List<AuditLogEntry> _entries = new();

    public void Add(AuditLogEntry entry) => _entries.Add(entry);
    public IReadOnlyList<AuditLogEntry> GetAll() => _entries.AsReadOnly();
}