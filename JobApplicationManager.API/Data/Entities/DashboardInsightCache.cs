namespace JobApplicationManager.API.Data.Entities;

public sealed class DashboardInsightCache
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string StatsProfileHash { get; set; } = string.Empty;
    public string ResponseJson { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
