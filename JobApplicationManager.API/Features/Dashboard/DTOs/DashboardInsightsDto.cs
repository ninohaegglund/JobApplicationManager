namespace JobApplicationManager.API.Features.Dashboard.DTOs;

public sealed class DashboardInsightsDto
{
    public string PipelineSummary { get; set; } = string.Empty;
    public List<DashboardInsightItemDto> Insights { get; set; } = [];
    public bool IsAiGenerated { get; set; }
}

public sealed class DashboardInsightItemDto
{
    public string Category { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Advice { get; set; } = string.Empty;
}

public sealed class DashboardInsightsInputDto
{
    public Dictionary<string, int> StatusCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public int ApplicationsLast7Days { get; set; }
    public int ApplicationsLast30Days { get; set; }
    public UserProfileSummaryDto Profile { get; set; } = new();
}

public sealed class UserProfileSummaryDto
{
    public string[] TargetRoles { get; set; } = [];
    public string[] TechnicalSkills { get; set; } = [];
    public string ProjectsAndExperience { get; set; } = string.Empty;
    public string[] PreferredLocations { get; set; } = [];
    public string[] Languages { get; set; } = [];
}
