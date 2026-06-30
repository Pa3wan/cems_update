namespace CEMS.Web.Models.Domain;

/// <summary>
/// Non-persisted, in-memory only — PRD Section 5.13.
/// Exists solely to give NotificationObserver something to populate.
/// Never added to DbContext or any DbSet.
/// </summary>
public class Notification
{
    public int Id { get; private set; }
    public int ParticipantId { get; private set; }
    public string Message { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public bool IsRead { get; private set; }

    private static int _nextId = 1;

    public Notification(int participantId, string message)
    {
        Id = _nextId++;
        ParticipantId = participantId;
        Message = message;
        CreatedAt = DateTime.UtcNow;
        IsRead = false;
    }

    public void MarkRead() => IsRead = true;
}