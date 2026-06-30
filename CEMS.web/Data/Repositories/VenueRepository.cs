using CEMS.Web.Data.Repositories.Interfaces;
using CEMS.Web.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace CEMS.Web.Data.Repositories;

public class VenueRepository : IVenueRepository
{
    private readonly ApplicationDbContext _context;

    public VenueRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Venue>> GetAllAsync()
    {
        return await _context.Venues.ToListAsync();
    }

    public async Task<Venue?> GetByIdAsync(int id)
    {
        return await _context.Venues.FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<Venue> AddAsync(Venue venue)
    {
        _context.Venues.Add(venue);
        await _context.SaveChangesAsync();
        return venue;
    }

    public async Task UpdateAsync(Venue venue)
    {
        _context.Venues.Update(venue);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _context.Venues.FindAsync(id);
        if (entity is not null)
        {
            _context.Venues.Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}