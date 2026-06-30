using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;

namespace CEMS.Web.Services.Events;

/// <summary>
/// Payload carried by the RegistrationStatusChanged C# event — PRD Section 8.5.
/// The Observer pattern subscribes to this via EventHandler[T] on RegistrationService.
/// </summary>
public class RegistrationStatusChangedEventArgs : EventArgs
{
    public Registration Registration { get; }
    public RegistrationStatus OldStatus { get; }
    public RegistrationStatus NewStatus { get; }
    public string ParticipantName { get; }
    public string EventName { get; }

    public RegistrationStatusChangedEventArgs(
        Registration registration,
        RegistrationStatus oldStatus,
        RegistrationStatus newStatus,
        string participantName,
        string eventName)
    {
        Registration = registration;
        OldStatus = oldStatus;
        NewStatus = newStatus;
        ParticipantName = participantName;
        EventName = eventName;
    }
}