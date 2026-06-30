using CEMS.Web.Models.Domain;
using CEMS.Web.Models.ViewModels;

namespace CEMS.Web.Mappers;

public static class RegistrationMapper
{
    public static RegistrationViewModel ToViewModel(Registration reg)
    {
        return new RegistrationViewModel
        {
            Id = reg.Id,
            ParticipantId = reg.ParticipantId,
            ParticipantName = reg.Participant?.FullName ?? string.Empty,
            EventId = reg.EventId,
            EventName = reg.Event?.Name ?? string.Empty,
            EventDate = reg.Event?.EventDate ?? DateTime.MinValue,
            Status = reg.Status,
            RegisteredAt = reg.RegistrationDate
        };
    }
}