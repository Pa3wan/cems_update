using CEMS.Web.Models.ViewModels;
using CEMS.Web.Services.Interfaces;
using CEMS.Web.Mappers;

namespace CEMS.Web.Services.Facades;

public class EventDetailsFacade : IEventDetailsFacade
{
    private readonly IEventService _eventService;
    private readonly IRegistrationService _registrationService;

    public EventDetailsFacade(IEventService eventService, IRegistrationService registrationService)
    {
        _eventService = eventService;
        _registrationService = registrationService;
    }

    public async Task<EventDetailsViewModel?> GetEventDetailsAsync(int eventId, int? participantId)
    {
        var @event = await _eventService.GetEventByIdAsync(eventId);
        if (@event is null)
            return null;

        var eventVm = EventMapper.ToViewModel(@event);

        // Call GetAgendaAsync to demonstrate Facade orchestrating the LinkedList subsystem
        try
        {
            var agenda = await _eventService.GetEventAgendaAsync(eventId);
            eventVm.Activities = agenda.Select(ActivityMapper.ToViewModel).ToList();
            eventVm.SelectedActivityIds = agenda.Select(a => a.Id).ToList();
        }
        catch
        {
            // If agenda call fails, keep mapper version — graceful fallback
        }

        var confirmedCount = await _registrationService.GetConfirmedCountAsync(eventId);
        var waitlistedCount = await _registrationService.GetWaitlistedCountAsync(eventId);

        eventVm.ConfirmedCount = confirmedCount;
        eventVm.WaitlistedCount = waitlistedCount;

        RegistrationViewModel? currentParticipantRegistration = null;
        if (participantId.HasValue)
        {
            var participantRegistrations = await _registrationService.GetByParticipantIdAsync(participantId.Value);
            var match = participantRegistrations.FirstOrDefault(r => r.EventId == eventId);
            if (match is not null)
                currentParticipantRegistration = RegistrationMapper.ToViewModel(match);
        }

        return new EventDetailsViewModel
        {
            Event = eventVm,
            ConfirmedCount = confirmedCount,
            WaitlistedCount = waitlistedCount,
            CurrentParticipantRegistration = currentParticipantRegistration
        };
    }
}