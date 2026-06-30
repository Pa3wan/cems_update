namespace CEMS.Web.Models.Domain;

public class Event
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTime EventDate { get; private set; }
    public TimeSpan StartTime { get; private set; }
    public TimeSpan EndTime { get; private set; }
    public int Capacity { get; private set; }            // max CONFIRMED registrations
    public bool AllowWaitlist { get; private set; } = true;
    public int WaitlistCapacity { get; private set; }    // max WAITLISTED registrations

    public int OrganizerId { get; private set; }
    public Admin? Organizer { get; private set; }

    public ICollection<EventVenue> EventVenues { get; set; } = new List<EventVenue>();
    public ICollection<EventActivity> EventActivities { get; set; } = new List<EventActivity>();
    public ICollection<Registration> Registrations { get; set; } = new List<Registration>();

    private Event() { } // EF Core

    public Event(string name, string description, DateTime eventDate, TimeSpan startTime,
                 TimeSpan endTime, int capacity, int organizerId,
                 bool allowWaitlist = true, int? waitlistCapacity = null)
    {
        Name = name;
        Description = description;
        EventDate = eventDate;
        StartTime = startTime;
        EndTime = endTime;
        Capacity = capacity;
        OrganizerId = organizerId;
        AllowWaitlist = allowWaitlist;
        WaitlistCapacity = waitlistCapacity ?? capacity; // default = Capacity, per Section 5.6
    }

    public void UpdateDetails(string name, string description, DateTime eventDate,
                               TimeSpan startTime, TimeSpan endTime, int capacity,
                               bool allowWaitlist, int waitlistCapacity)
    {
        Name = name;
        Description = description;
        EventDate = eventDate;
        StartTime = startTime;
        EndTime = endTime;
        Capacity = capacity;
        AllowWaitlist = allowWaitlist;
        WaitlistCapacity = waitlistCapacity;
    }
}