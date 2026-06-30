using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;

namespace CEMS.Web.Data.Repositories.Interfaces;

public interface IRegistrationRepository
{
    Task<Registration?> GetByIdAsync(int id);

    // Used by Section 8.1 step 1: find any active (Confirmed/Waitlisted) registration
    Task<Registration?> GetActiveRegistrationAsync(int participantId, int eventId);

    // Used by Section 8.1 steps 2/5a: count Confirmed or Waitlisted rows for an event
    Task<int> CountByStatusAsync(int eventId, RegistrationStatus status);

    // Used by Section 8.1 promotion flow: oldest-first, ready to feed into a Queue<T>
    Task<List<Registration>> GetWaitlistedOrderedAsync(int eventId);

    Task<List<Registration>> GetByParticipantIdAsync(int participantId);
    Task<Registration> AddAsync(Registration registration);
    Task UpdateAsync(Registration registration);
}