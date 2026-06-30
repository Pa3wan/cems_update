using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;
using CEMS.Web.Services.Events;
using CEMS.Web.Services.Stores;

namespace CEMS.Web.Services.Observers;

public class NotificationObserver : IRegistrationObserver
{
    private readonly INotificationStore _store;

    public NotificationObserver(INotificationStore store)
    {
        _store = store;
    }

    public void OnRegistrationStatusChanged(
        object? sender,
        RegistrationStatusChangedEventArgs e)
    {
        string message = e.NewStatus switch
        {
            RegistrationStatus.Confirmed =>
                $"You have been confirmed for '{e.EventName}'.",
            RegistrationStatus.Waitlisted =>
                $"You have been added to the waitlist for '{e.EventName}'.",
            RegistrationStatus.Cancelled =>
                $"Your registration for '{e.EventName}' has been cancelled.",
            _ => $"Your registration status for '{e.EventName}' changed to {e.NewStatus}."
        };

        _store.Add(new Notification(e.Registration.ParticipantId, message));
    }
}