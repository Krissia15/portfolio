
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace portfolio.Models;

public class Project
{
    public long ProjectId { get; set; }

    [Required]
    public long CourseId { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [RegularExpression(
        @"(?i)^https?://\S+$",
        ErrorMessage = "Please enter a valid HTTP or HTTPS video URL.")]
    public string? VideoUrl { get; set; }

    [NotMapped]
    public string? ImageUrls { get; set; }
}
