using JobApplicationManager.API.Data.Enums;

namespace JobApplicationManager.API.Features.Applications.DTOs;

public class JobApplicationResponse
{
    public int Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string RoleTitle { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public ApplicationQuality ApplicationQuality { get; set; } = ApplicationQuality.Unrated;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
