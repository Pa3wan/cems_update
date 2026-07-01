using CEMS.Web.Data.Repositories.Interfaces;
using CEMS.Web.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace CEMS.Web.Data.Repositories;

public class EventRepository : IEventRepository
{
    private readonly ApplicationDbContext _context;

    public EventRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Event>> GetAllWithDetailsAsync()
    {
        return await _context.Events
            .Include(e => e.Organizer)
            .Include(e => e.EventVenues).ThenInclude(ev => ev.Venue)
            .Include(e => e.EventActivities).ThenInclude(ea => ea.Activity)
            .Include(e => e.Registrations)
            .ToListAsync();
    }

    public async Task<Event?> GetByIdWithDetailsAsync(int id)
    {
        return await _context.Events
            .Include(e => e.Organizer)
            .Include(e => e.EventVenues).ThenInclude(ev => ev.Venue)
            .Include(e => e.EventActivities).ThenInclude(ea => ea.Activity)
            .Include(e => e.Registrations)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<Event> AddAsync(Event @event)
    {
        _context.Events.Add(@event);
        await _context.SaveChangesAsync();
        return @event;
    }

    public async Task UpdateAsync(Event @event)
    {
        _context.Events.Update(@event);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _context.Events.FindAsync(id);
        if (entity is not null)
        {
            _context.Events.Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Events.AnyAsync(e => e.Id == id);
    }
}