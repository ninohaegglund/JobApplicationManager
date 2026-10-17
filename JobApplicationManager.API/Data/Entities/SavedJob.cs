namespace JobApplicationManager.API.Data.Entities;

public class SavedJob
{
    public int Id { get; set; }
    public Guid UserId { get; set; }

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
    public string? MatchReasonsJson { get; set; }

    public int? JobApplicationId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
