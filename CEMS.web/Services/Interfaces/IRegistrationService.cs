using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;

namespace CEMS.Web.Services.Interfaces;

public interface IRegistrationService
{
    Task<Registration> RegisterAsync(int participantId, int eventId);
    Task CancelAsync(int registrationId);
    Task<List<Registration>> GetByParticipantIdAsync(int participantId);
    Task<int> GetConfirmedCountAsync(int eventId);
    Task<int> GetWaitlistedCountAsync(int eventId);
    Task<List<Registration>> GetWaitlistForEventAsync(int eventId);
    Task<List<Registration>> GetAllRegistrationsForEventAsync(int eventId);
    Task PromoteFromWaitlistAsync(int registrationId);
}