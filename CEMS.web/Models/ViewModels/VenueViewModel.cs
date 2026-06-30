using System.ComponentModel.DataAnnotations;

namespace CEMS.Web.Models.ViewModels;

public class VenueViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Venue name is required.")]
    [StringLength(150, ErrorMessage = "Name cannot exceed 150 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required.")]
    [StringLength(300, ErrorMessage = "Address cannot exceed 300 characters.")]
    public string Address { get; set; } = string.Empty;

    [Range(1, 100000, ErrorMessage = "Capacity must be at least 1.")]
    public int Capacity { get; set; }
}