namespace CEMS.Web.Models.ViewModels;

public class EventFilterViewModel
{
    public string? Keyword { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public int? VenueId { get; set; }
    public int? ActivityId { get; set; }
}