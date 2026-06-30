using CEMS.Web.Models.Domain;

namespace CEMS.Web.Services.Stores;

/// <summary>
/// Singleton in-memory store for participant notifications — PRD Section 8.5.
/// Registered as Singleton so notifications survive across requests.
/// </summary>
public interface INotificationStore
{
    void Add(Notification notification);
    IReadOnlyList<Notification> GetForParticipant(int participantId);
    void MarkRead(int notificationId);
}

public class NotificationStore : INotificationStore
{
    private readonly List<Notification> _notifications = new();

    public void Add(Notification notification) => _notifications.Add(notification);

    public IReadOnlyList<Notification> GetForParticipant(int participantId)
        => _notifications.Where(n => n.ParticipantId == participantId).ToList().AsReadOnly();

    public void MarkRead(int notificationId)
    {
        Notification? n = _notifications.FirstOrDefault(n => n.Id == notificationId);
        n?.MarkRead();
    }
}