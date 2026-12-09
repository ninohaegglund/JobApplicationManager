namespace JobApplicationManager.API.Features.Profile.DTOs;

public class UserSkillProfileDto
{
    public string Headline { get; set; } = string.Empty;
    public string[] TargetRoles { get; set; } = [];
    public string[] TechnicalSkills { get; set; } = [];
    public string ProjectsAndExperience { get; set; } = string.Empty;
    public string[] PreferredLocations { get; set; } = [];
    public string[] Languages { get; set; } = [];
    public DateTime? UpdatedAt { get; set; }
}
