using CEMS.Web.Models.Domain;

namespace CEMS.Web.Data.Repositories.Interfaces;

public interface IParticipantRepository
{
    Task<List<Participant>> GetAllAsync();
    Task<Participant?> GetByIdAsync(int id);
    Task<Participant?> GetByEmailAsync(string email);
    Task<Participant> AddAsync(Participant participant);
    Task UpdateAsync(Participant participant);
    Task DeleteAsync(int id);
}