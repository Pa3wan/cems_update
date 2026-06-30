using CEMS.Web.Models.Domain;
using CEMS.Web.Models.ViewModels;

namespace CEMS.Web.Services.Interfaces;

public interface IEventService
{
    //CRUD
    Task<List<Event>> GetAllEventsAsync();
    Task<Event?> GetEventByIdAsync(int id);
    Task CreateEventAsync(EventViewModel vm);
    Task UpdateEventAsync(EventViewModel vm);
    Task DeleteEventAsync(int id);

    Task<List<Event>> GetSortedEventsAsync();                          // insertion sort by date
    Task<List<Event>> SearchEventsAsync(DateTime date);                // binary search
    Task<List<Event>> SearchEventsAsync(string keyword);               // linear search
    Task<List<Event>> FilterEventsAsync(EventFilterViewModel filter);  // combined filter

    // ── Agenda / LinkedList (Section 8.3) ─────────────────────────────────
    Task<LinkedList<Activity>> GetEventAgendaAsync(int eventId);
    Task MoveActivityUpAsync(int eventId, int activityId);
    Task MoveActivityDownAsync(int eventId, int activityId);
}