using CEMS.Web.Data.Repositories.Interfaces;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CEMS.Web.Data.Repositories;

public class RegistrationRepository : IRegistrationRepository
{
    private readonly ApplicationDbContext _context;

    public RegistrationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Registration?> GetByIdAsync(int id)
    {
        return await _context.Registrations.FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<Registration?> GetActiveRegistrationAsync(int participantId, int eventId)
    {
        return await _context.Registrations.FirstOrDefaultAsync(r =>
            r.ParticipantId == participantId &&
            r.EventId == eventId &&
            r.Status != RegistrationStatus.Cancelled);
    }

    public async Task<int> CountByStatusAsync(int eventId, RegistrationStatus status)
    {
        return await _context.Registrations.CountAsync(r =>
            r.EventId == eventId && r.Status == status);
    }

    public async Task<List<Registration>> GetWaitlistedOrderedAsync(int eventId)
    {
        return await _context.Registrations
            .Include(r => r.Participant)
            .Where(r => r.EventId == eventId && r.Status == RegistrationStatus.Waitlisted)
            .OrderBy(r => r.RegistrationDate)
            .ToListAsync();
    }

    public async Task<List<Registration>> GetByParticipantIdAsync(int participantId)
    {
        return await _context.Registrations
            .Include(r => r.Event)
            .Where(r => r.ParticipantId == participantId)
            .ToListAsync();
    }

    public async Task<List<Registration>> GetAllForEventAsync(int eventId)
    {
        return await _context.Registrations
            .Include(r => r.Participant)
            .Where(r => r.EventId == eventId)
            .OrderByDescending(r => r.Status == RegistrationStatus.Confirmed)
            .ThenByDescending(r => r.Status == RegistrationStatus.Waitlisted)
            .ThenBy(r => r.RegistrationDate)
            .ToListAsync();
    }

    public async Task<Registration> AddAsync(Registration registration)
    {
        _context.Registrations.Add(registration);
        await _context.SaveChangesAsync();
        return registration;
    }

    public async Task UpdateAsync(Registration registration)
    {
        _context.Registrations.Update(registration);
        await _context.SaveChangesAsync();
    }
}