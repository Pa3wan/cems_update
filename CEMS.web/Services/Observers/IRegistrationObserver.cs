using CEMS.Web.Services.Events;

namespace CEMS.Web.Services.Observers;
public interface IRegistrationObserver
{
    void OnRegistrationStatusChanged(object? sender, RegistrationStatusChangedEventArgs e);
}