namespace JobApplicationManager.API.Data.Entities;

public class UserSkillProfile
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Headline { get; set; } = string.Empty;
    public string TargetRoles { get; set; } = string.Empty;
    public string TechnicalSkills { get; set; } = string.Empty;
    public string ProjectsAndExperience { get; set; } = string.Empty;
    public string PreferredLocations { get; set; } = string.Empty;
    public string Languages { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
