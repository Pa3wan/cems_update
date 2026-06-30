using CEMS.Web.Models.ViewModels;

namespace CEMS.Web.Services.Interfaces;

public interface IEventDetailsFacade
{
    Task<EventDetailsViewModel?> GetEventDetailsAsync(int eventId, int? participantId);
}