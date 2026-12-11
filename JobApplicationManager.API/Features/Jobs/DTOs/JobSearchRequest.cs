namespace JobApplicationManager.API.Features.Jobs.DTOs;

public class JobSearchRequest
{
    public string? Q { get; set; }
    public List<string> Roles { get; set; } = new();
    public List<string> Keywords { get; set; } = new();
    public List<string> Locations { get; set; } = new();
    public List<string> ExcludedKeywords { get; set; } = new();
    public string? EmploymentType { get; set; }
    public bool? Remote { get; set; }
    public string? Sort { get; set; } = "pubdate-desc";
    public string? PublishedAfter { get; set; }
    public bool ExcludeSenior { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool UserHasSeniorExperience { get; set; }
    public int Offset { get; set; } = 0;
    public int Limit { get; set; } = 10;
}
