using CEMS.Web.Data.Repositories.Interfaces;
using CEMS.Web.Exceptions;
using CEMS.Web.Mappers;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.ViewModels;
using CEMS.Web.Services.Algorithms;
using CEMS.Web.Services.Interfaces;

namespace CEMS.Web.Services;

public class EventService : IEventService
{
    private readonly IEventRepository _eventRepo;
    private readonly IActivityRepository _activityRepo;

    public EventService(IEventRepository eventRepo, IActivityRepository activityRepo)
    {
        _eventRepo = eventRepo;
        _activityRepo = activityRepo;
    }

    // ── CRUD ──────────────────────────────────────────────────────────────

    public async Task<List<Event>> GetAllEventsAsync()
        => await _eventRepo.GetAllWithDetailsAsync();

    public async Task<Event?> GetEventByIdAsync(int id)
        => await _eventRepo.GetByIdWithDetailsAsync(id);

    public async Task CreateEventAsync(EventViewModel vm)
    {
        if (vm.EventDate.Date <= DateTime.Today)
            throw new InvalidEventDateException(
                $"Event date must be in the future. Provided: {vm.EventDate:d}");

        Event newEvent = EventMapper.ToDomain(vm);

        // Add the event first so EF assigns it an Id
        await _eventRepo.AddAsync(newEvent);

        // Build junction records using constructors (private setters — PRD Section 5)
        foreach (int venueId in vm.SelectedVenueIds)
            newEvent.EventVenues.Add(new EventVenue(newEvent.Id, venueId));

        for (int i = 0; i < vm.SelectedActivityIds.Count; i++)
            newEvent.EventActivities.Add(
                new EventActivity(newEvent.Id, vm.SelectedActivityIds[i], i + 1));

        // Persist the junction records
        await _eventRepo.UpdateAsync(newEvent);
    }

    public async Task UpdateEventAsync(EventViewModel vm)
    {
        Event ev = await _eventRepo.GetByIdWithDetailsAsync(vm.Id)
            ?? throw new NotFoundException($"Event {vm.Id} not found.");

        if (vm.EventDate.Date <= DateTime.Today)
            throw new InvalidEventDateException(
                $"Event date must be in the future. Provided: {vm.EventDate:d}");

        EventMapper.ApplyToExisting(vm, ev);

        // Replace venue junctions
        ev.EventVenues.Clear();
        foreach (int venueId in vm.SelectedVenueIds)
            ev.EventVenues.Add(new EventVenue(ev.Id, venueId));

        // Replace activity junctions, preserving new order
        ev.EventActivities.Clear();
        for (int i = 0; i < vm.SelectedActivityIds.Count; i++)
            ev.EventActivities.Add(
                new EventActivity(ev.Id, vm.SelectedActivityIds[i], i + 1));

        await _eventRepo.UpdateAsync(ev);
    }

    public async Task DeleteEventAsync(int id)
    {
        if (!await _eventRepo.ExistsAsync(id))
            throw new NotFoundException($"Event {id} not found.");

        await _eventRepo.DeleteAsync(id);
    }


    public async Task<List<Event>> GetSortedEventsAsync()
    {
        List<Event> events = await _eventRepo.GetAllWithDetailsAsync();
        EventSearchAlgorithms.InsertionSortByDate(events);   // hand-written, not OrderBy
        return events;
    }

    public async Task<List<Event>> SearchEventsAsync(DateTime date)
    {
        List<Event> events = await _eventRepo.GetAllWithDetailsAsync();
        EventSearchAlgorithms.InsertionSortByDate(events);   // must sort before binary search
        return EventSearchAlgorithms.BinarySearchByDate(events, date);
    }

    public async Task<List<Event>> SearchEventsAsync(string keyword)
    {
        List<Event> events = await _eventRepo.GetAllWithDetailsAsync();
        return EventSearchAlgorithms.LinearKeywordSearch(events, keyword);
    }

    public async Task<List<Event>> FilterEventsAsync(EventFilterViewModel filter)
    {
        List<Event> events = await _eventRepo.GetAllWithDetailsAsync();
        EventSearchAlgorithms.InsertionSortByDate(events);

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
            events = EventSearchAlgorithms.LinearKeywordSearch(events, filter.Keyword);

        if (filter.DateFrom.HasValue)
            events = events.Where(e => e.EventDate.Date >= filter.DateFrom.Value.Date).ToList();

        if (filter.DateTo.HasValue)
            events = events.Where(e => e.EventDate.Date <= filter.DateTo.Value.Date).ToList();

        if (filter.VenueId.HasValue)
            events = events
                .Where(e => e.EventVenues.Any(ev => ev.VenueId == filter.VenueId.Value))
                .ToList();

        if (filter.ActivityId.HasValue)
            events = events
                .Where(e => e.EventActivities.Any(ea => ea.ActivityId == filter.ActivityId.Value))
                .ToList();

        return events;
    }

    // ── Agenda / LinkedList — PRD Section 8.3 ────────────────────────────

    public async Task<LinkedList<Activity>> GetEventAgendaAsync(int eventId)
    {
        Event ev = await _eventRepo.GetByIdWithDetailsAsync(eventId)
            ?? throw new NotFoundException($"Event {eventId} not found.");

        var agenda = new LinkedList<Activity>();

        foreach (EventActivity ea in ev.EventActivities.OrderBy(x => x.SequenceOrder))
            agenda.AddLast(ea.Activity!);

        return agenda;
    }

    public async Task MoveActivityUpAsync(int eventId, int activityId)
    {
        Event ev = await _eventRepo.GetByIdWithDetailsAsync(eventId)
            ?? throw new NotFoundException($"Event {eventId} not found.");

        var agenda = new LinkedList<Activity>();
        foreach (EventActivity ea in ev.EventActivities.OrderBy(x => x.SequenceOrder))
            agenda.AddLast(ea.Activity!);

        // Find the node to move up
        LinkedListNode<Activity>? node = agenda.First;
        while (node != null && node.Value.Id != activityId)
            node = node.Next;

        // Already first — nothing to do
        if (node == null || node.Previous == null)
            return;

        // Remove from current position, insert before its predecessor
        LinkedListNode<Activity> predecessor = node.Previous;
        agenda.Remove(node.Value);                 // Remove(T value) — correct overload
        agenda.AddBefore(predecessor, node.Value);

        PersistAgendaOrder(ev, agenda);
        await _eventRepo.UpdateAsync(ev);
    }

    public async Task MoveActivityDownAsync(int eventId, int activityId)
    {
        Event ev = await _eventRepo.GetByIdWithDetailsAsync(eventId)
            ?? throw new NotFoundException($"Event {eventId} not found.");

        var agenda = new LinkedList<Activity>();
        foreach (EventActivity ea in ev.EventActivities.OrderBy(x => x.SequenceOrder))
            agenda.AddLast(ea.Activity!);

        // Find the node to move down
        LinkedListNode<Activity>? node = agenda.First;
        while (node != null && node.Value.Id != activityId)
            node = node.Next;

        // Already last — nothing to do
        if (node == null || node.Next == null)
            return;

        // Remove from current position, insert after its successor
        LinkedListNode<Activity> successor = node.Next;
        agenda.Remove(node.Value);                 // Remove(T value) — correct overload
        agenda.AddAfter(successor, node.Value);

        PersistAgendaOrder(ev, agenda);
        await _eventRepo.UpdateAsync(ev);
    }

    /// <summary>
    /// Writes the LinkedList ordering back to EventActivity.SequenceOrder.
    /// Called after every agenda move — PRD Section 8.3.
    /// </summary>
    private static void PersistAgendaOrder(Event ev, LinkedList<Activity> agenda)
    {
        int order = 1;
        LinkedListNode<Activity>? node = agenda.First;

        while (node != null)
        {
            EventActivity? ea = ev.EventActivities
                .FirstOrDefault(x => x.ActivityId == node.Value.Id);

            if (ea != null)
                ea.SetSequenceOrder(order);

            order++;
            node = node.Next;
        }
    }
}