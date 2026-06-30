using CEMS.Web.Models.Domain;

namespace CEMS.Web.Data.Repositories.Interfaces;

public interface IEventRepository
{
    Task<List<Event>> GetAllWithDetailsAsync();          // includes Organizer, Venues, Activities
    Task<Event?> GetByIdWithDetailsAsync(int id);
    Task<Event> AddAsync(Event @event);
    Task UpdateAsync(Event @event);
    Task DeleteAsync(int id);
    Task<bool> ExistsAsync(int id);
}