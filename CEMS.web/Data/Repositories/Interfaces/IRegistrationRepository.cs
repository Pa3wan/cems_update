using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;

namespace CEMS.Web.Data.Repositories.Interfaces;

public interface IRegistrationRepository
{
    Task<Registration?> GetByIdAsync(int id);
    Task<Registration?> GetActiveRegistrationAsync(int participantId, int eventId);
    Task<int> CountByStatusAsync(int eventId, RegistrationStatus status);
    Task<List<Registration>> GetWaitlistedOrderedAsync(int eventId);
    Task<List<Registration>> GetByParticipantIdAsync(int participantId);
    Task<List<Registration>> GetAllForEventAsync(int eventId);
    Task<Registration> AddAsync(Registration registration);
    Task UpdateAsync(Registration registration);
}