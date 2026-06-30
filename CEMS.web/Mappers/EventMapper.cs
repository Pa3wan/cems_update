using CEMS.Web.Models.Domain;
using CEMS.Web.Models.ViewModels;

namespace CEMS.Web.Mappers;

public static class EventMapper
{
    public static EventViewModel ToViewModel(Event ev)
    {
        var orderedActivities = ev.EventActivities
            .OrderBy(ea => ea.SequenceOrder)
            .Select(ea => ea.Activity != null ? ActivityMapper.ToViewModel(ea.Activity) : null!)
            .Where(a => a != null)
            .ToList();

        return new EventViewModel
        {
            Id = ev.Id,
            Name = ev.Name,
            Description = ev.Description,
            EventDate = ev.EventDate,
            StartTime = ev.StartTime,
            EndTime = ev.EndTime,
            Capacity = ev.Capacity,
            AllowWaitlist = ev.AllowWaitlist,
            WaitlistCapacity = ev.WaitlistCapacity,
            OrganizerId = ev.OrganizerId,
            OrganizerName = ev.Organizer?.FullName ?? string.Empty,
            SelectedVenueIds = ev.EventVenues.Select(ev2 => ev2.VenueId).ToList(),
            Venues = ev.EventVenues
                                    .Where(ev2 => ev2.Venue != null)
                                    .Select(ev2 => VenueMapper.ToViewModel(ev2.Venue!))
                                    .ToList(),
            SelectedActivityIds = orderedActivities.Select(a => a.Id).ToList(),
            Activities = orderedActivities
        };
    }

    public static Event ToDomain(EventViewModel vm)
    {
        return new Event(
            vm.Name,
            vm.Description,
            vm.EventDate,
            vm.StartTime,                                                   // ← was missing
            vm.EndTime,                                                     // ← was missing
            vm.Capacity,
            vm.OrganizerId,
            vm.AllowWaitlist,
            vm.WaitlistCapacity == 0 ? vm.Capacity : vm.WaitlistCapacity
        );
    }

    public static void ApplyToExisting(EventViewModel vm, Event ev)
    {
        ev.UpdateDetails(
            vm.Name,
            vm.Description,
            vm.EventDate,
            vm.StartTime,                                                   // ← was missing
            vm.EndTime,                                                     // ← was missing
            vm.Capacity,
            vm.AllowWaitlist,
            vm.WaitlistCapacity == 0 ? vm.Capacity : vm.WaitlistCapacity
        );
    }
}