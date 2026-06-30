namespace CEMS.Web.Models.ViewModels;

public class EventDetailsViewModel
{
    public EventViewModel Event { get; set; } = new();
    public int ConfirmedCount { get; set; }
    public int WaitlistedCount { get; set; }
    public RegistrationViewModel? CurrentParticipantRegistration { get; set; }
}