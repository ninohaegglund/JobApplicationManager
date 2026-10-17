using System.ComponentModel.DataAnnotations;
using JobApplicationManager.API.Data.Enums;

namespace JobApplicationManager.API.Features.Applications.DTOs;

public class CreateJobApplicationRequest
{
    [Required]
    [MaxLength(200)]
    public string CompanyName { get; set; } = string.Empty;
    [Required]
    [MaxLength(200)]
    public string RoleTitle { get; set; } = string.Empty;
    [Required]
    public string Status { get; set; } = "Draft";
    [EnumDataType(typeof(ApplicationQuality))]
    public ApplicationQuality ApplicationQuality { get; set; } = ApplicationQuality.Unrated;
    [MaxLength(2000)]
    public string? Notes { get; set; }
    [MaxLength(100)]
    public string? ExternalJobId { get; set; }
    [MaxLength(1000)]
    public string? SourceUrl { get; set; }
    [MaxLength(1000)]
    public string? ApplicationUrl { get; set; }
    public string? Description { get; set; }
    [MaxLength(300)]
    public string? Location { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset? ApplicationDeadline { get; set; }
}
