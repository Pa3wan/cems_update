namespace CEMS.Web.Models.Domain;

public class EventVenue
{
    public int EventId { get; private set; }
    public Event? Event { get; private set; }

    public int VenueId { get; private set; }
    public Venue? Venue { get; private set; }

    private EventVenue() { } // EF Core

    public EventVenue(int eventId, int venueId)
    {
        EventId = eventId;
        VenueId = venueId;
    }
}