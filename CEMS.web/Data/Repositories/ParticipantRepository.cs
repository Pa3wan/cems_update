using CEMS.Web.Data.Repositories.Interfaces;
using CEMS.Web.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace CEMS.Web.Data.Repositories;

public class ParticipantRepository : IParticipantRepository
{
    private readonly ApplicationDbContext _context;

    public ParticipantRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Participant>> GetAllAsync()
    {
        return await _context.Participants.ToListAsync();
    }

    public async Task<Participant?> GetByIdAsync(int id)
    {
        return await _context.Participants.FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Participant?> GetByEmailAsync(string email)
    {
        return await _context.Participants
            .FirstOrDefaultAsync(p => p.Email.ToLower() == email.ToLower());
    }

    public async Task<Participant> AddAsync(Participant participant)
    {
        _context.Participants.Add(participant);
        await _context.SaveChangesAsync();
        return participant;
    }

    public async Task UpdateAsync(Participant participant)
    {
        _context.Participants.Update(participant);
        await _context.SaveChangesAsync();
    }
    public async Task DeleteAsync(int id)
    {
        var participant = await _context.Set<Participant>().FindAsync(id);
        if (participant is not null)
        {
            _context.Set<Participant>().Remove(participant);
            await _context.SaveChangesAsync();
        }
    }
}