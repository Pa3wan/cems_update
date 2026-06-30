using System.ComponentModel.DataAnnotations;

namespace CEMS.Web.Models.ViewModels;

public class ActivityViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Activity name is required.")]
    [StringLength(150, ErrorMessage = "Name cannot exceed 150 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Activity type is required.")]
    [StringLength(100)]
    public string Type { get; set; } = string.Empty;
}