using JobApplicationManager.API.Features.Profile.DTOs;
using JobApplicationManager.API.Features.Dashboard.DTOs;

namespace JobApplicationManager.API.Features.Profile.Interfaces;

public interface IGeminiJobAdvisorService
{
    Task<UserSkillProfileDto> ExtractProfileAsync(string scrubbedText, CancellationToken cancellationToken);
    Task<JobAnalysisDto> AnalyzeAsync(UserSkillProfileDto profile, string jobText, CancellationToken cancellationToken);
    Task<DashboardInsightsDto> GenerateDashboardInsightsAsync(DashboardInsightsInputDto input, CancellationToken cancellationToken);
}
