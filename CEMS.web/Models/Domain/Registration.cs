using CEMS.Web.Models.Domain.Enums;

namespace CEMS.Web.Models.Domain;

public class Registration
{
    public int Id { get; private set; }
    public int ParticipantId { get; private set; }
    public Participant? Participant { get; private set; }
    public int EventId { get; private set; }
    public Event? Event { get; private set; }
    public DateTime RegistrationDate { get; private set; }
    public RegistrationStatus Status { get; private set; }

    private Registration() { } // EF Core

    public Registration(int participantId, int eventId, RegistrationStatus status)
    {
        ParticipantId = participantId;
        EventId = eventId;
        RegistrationDate = DateTime.UtcNow;
        Status = status;
    }

    // Used by RegistrationService when cancelling/promoting — Section 8.1
    public void SetStatus(RegistrationStatus status)
    {
        Status = status;
    }
}