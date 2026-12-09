using JobApplicationManager.API.Features.Profile.DTOs;

namespace JobApplicationManager.API.Features.Profile.Interfaces;

public interface IUserSkillProfileService
{
    Task<UserSkillProfileDto> GetAsync(Guid userId);
    Task<UserSkillProfileDto> SaveAsync(Guid userId, UserSkillProfileDto profile);
    Task<UserSkillProfileDto?> ImportPdfAsync(Guid userId, ImportPdfRequest request, CancellationToken cancellationToken);
    Task<JobAnalysisDto?> AnalyzeApplicationAsync(Guid userId, int applicationId, CancellationToken cancellationToken);
    Task<JobAnalysisDto?> AnalyzeJobAsync(Guid userId, string jobText, CancellationToken cancellationToken);
}
