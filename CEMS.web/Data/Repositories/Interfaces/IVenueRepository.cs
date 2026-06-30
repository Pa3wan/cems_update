using CEMS.Web.Models.Domain;

namespace CEMS.Web.Data.Repositories.Interfaces;

public interface IVenueRepository
{
    Task<List<Venue>> GetAllAsync();
    Task<Venue?> GetByIdAsync(int id);
    Task<Venue> AddAsync(Venue venue);
    Task UpdateAsync(Venue venue);
    Task DeleteAsync(int id);
}