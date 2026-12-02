
using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

public class Course
{
    public long CourseId { get; set; }

    [Required]
    [StringLength(20)]
    [RegularExpression(@"^[A-Za-z0-9_-]+$",
        ErrorMessage = "Use only letters, numbers, hyphens, and underscores.")]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }
}
