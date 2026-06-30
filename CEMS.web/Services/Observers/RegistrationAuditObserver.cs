using CEMS.Web.Models.Domain;
using CEMS.Web.Services.Events;
using CEMS.Web.Services.Stores;

namespace CEMS.Web.Services.Observers;

public class RegistrationAuditObserver : IRegistrationObserver
{
    private readonly IAuditLogStore _store;

    public RegistrationAuditObserver(IAuditLogStore store)
    {
        _store = store;
    }

    /// <summary>
    /// Called by the C# event system whenever a registration status changes.
    /// </summary>
    public void OnRegistrationStatusChanged(
        object? sender,
        RegistrationStatusChangedEventArgs e)
    {
        string action = $"{e.OldStatus} → {e.NewStatus}";
        string detail =
            $"{e.ParticipantName} | Event: '{e.EventName}' | " +
            $"RegistrationId: {e.Registration.Id} | " +
            $"At: {DateTime.UtcNow:u}";

        _store.Add(new AuditLogEntry(action, detail));
    }
}