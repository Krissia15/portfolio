
using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

public class ProjectImage
{
    [Required]
    public long ProjectId { get; set; }

    [Required]
    [Url(ErrorMessage = "Please enter a valid image URL.")]
    public string ImageUrl { get; set; } = string.Empty;
}
