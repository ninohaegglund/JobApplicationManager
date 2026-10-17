namespace JobApplicationManager.API.Features.SavedJobs.DTOs;

public class SavedJobResponse
{
    public int Id { get; set; }
    public string ExternalJobId { get; set; } = string.Empty;
    public string Headline { get; set; } = string.Empty;
    public string EmployerName { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? Region { get; set; }
    public string? Description { get; set; }
    public string? DescriptionFormatted { get; set; }
    public string? EmploymentType { get; set; }
    public string? WorkingHoursType { get; set; }
    public int? ScopeOfWorkMin { get; set; }
    public int? ScopeOfWorkMax { get; set; }
    public bool? Remote { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset? ApplicationDeadline { get; set; }
    public string? WebpageUrl { get; set; }
    public string? ApplicationUrl { get; set; }
    public int MatchScore { get; set; }
    public IReadOnlyCollection<string> MatchReasons { get; set; } = Array.Empty<string>();
    public int? JobApplicationId { get; set; }
    public DateTime CreatedAt { get; set; }
}
