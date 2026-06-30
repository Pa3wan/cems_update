using System.ComponentModel.DataAnnotations;

namespace CEMS.Web.Models.ViewModels;

public class EventViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Event name is required.")]
    [StringLength(200, ErrorMessage = "Name cannot exceed 200 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Event date is required.")]
    public DateTime EventDate { get; set; } = DateTime.Today.AddDays(1);
    public TimeSpan StartTime { get; set; } = new TimeSpan(9, 0, 0);
    public TimeSpan EndTime { get; set; } = new TimeSpan(17, 0, 0);

    [Range(1, 100000, ErrorMessage = "Capacity must be at least 1.")]
    public int Capacity { get; set; }

    public bool AllowWaitlist { get; set; } = true;

    [Range(0, 100000, ErrorMessage = "Waitlist capacity cannot be negative.")]
    public int WaitlistCapacity { get; set; }

    // Organiser
    public int OrganizerId { get; set; }
    public string OrganizerName { get; set; } = string.Empty;

    // Linked venues (many-to-many via EventVenue)
    public List<int> SelectedVenueIds { get; set; } = new();
    public List<VenueViewModel> Venues { get; set; } = new();

    // Linked activities — ordered by SequenceOrder (the LinkedList agenda)
    public List<int> SelectedActivityIds { get; set; } = new();
    public List<ActivityViewModel> Activities { get; set; } = new();

    // Read-only counts — populated by the service/facade, never posted back
    public int ConfirmedCount { get; set; }
    public int WaitlistedCount { get; set; }
}