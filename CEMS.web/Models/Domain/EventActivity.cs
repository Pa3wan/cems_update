namespace CEMS.Web.Models.Domain;

public class EventActivity
{
    public int EventId { get; private set; }
    public Event? Event { get; private set; }

    public int ActivityId { get; private set; }
    public Activity? Activity { get; private set; }

    public int SequenceOrder { get; private set; } // persisted agenda position — Section 8.3

    private EventActivity() { } // EF Core

    public EventActivity(int eventId, int activityId, int sequenceOrder)
    {
        EventId = eventId;
        ActivityId = activityId;
        SequenceOrder = sequenceOrder;
    }

    public void SetSequenceOrder(int sequenceOrder)
    {
        SequenceOrder = sequenceOrder;
    }
}