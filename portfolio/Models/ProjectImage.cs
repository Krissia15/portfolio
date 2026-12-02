using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

public class ProjectImage
{
    [Required]
    public long ProjectId { get; set; }

    [Required]
    [RegularExpression(
        @"(?i)^(https?://\S+|/images/[A-Za-z0-9._-]+\.(png|jpe?g|webp|gif))$",
        ErrorMessage = "Enter a valid image URL or a valid image path inside wwwroot/images."
    )]
    public string ImageUrl { get; set; } = string.Empty;
}