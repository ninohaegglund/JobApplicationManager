using JobApplicationManager.API.Features.Profile.DTOs;

namespace JobApplicationManager.API.Features.Profile.Interfaces;

public interface IGeminiJobAdvisorService
{
    Task<UserSkillProfileDto> ExtractProfileAsync(string scrubbedText, CancellationToken cancellationToken);
    Task<JobAnalysisDto> AnalyzeAsync(UserSkillProfileDto profile, string jobText, CancellationToken cancellationToken);
}
