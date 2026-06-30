using CEMS.Web.Data.Repositories.Interfaces;
using CEMS.Web.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace CEMS.Web.Data.Repositories;

public class ActivityRepository : IActivityRepository
{
    private readonly ApplicationDbContext _context;

    public ActivityRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Activity>> GetAllAsync()
    {
        return await _context.Activities.ToListAsync();
    }

    public async Task<Activity?> GetByIdAsync(int id)
    {
        return await _context.Activities.FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<Activity> AddAsync(Activity activity)
    {
        _context.Activities.Add(activity);
        await _context.SaveChangesAsync();
        return activity;
    }

    public async Task UpdateAsync(Activity activity)
    {
        _context.Activities.Update(activity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _context.Activities.FindAsync(id);
        if (entity is not null)
        {
            _context.Activities.Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}