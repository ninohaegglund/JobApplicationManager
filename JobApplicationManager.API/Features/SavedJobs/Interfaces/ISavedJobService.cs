using JobApplicationManager.API.Features.Applications.DTOs;
using JobApplicationManager.API.Features.Jobs.DTOs;
using JobApplicationManager.API.Features.SavedJobs.DTOs;

namespace JobApplicationManager.API.Features.SavedJobs.Interfaces;

public interface ISavedJobService
{
    Task<SavedJobResponse?> CreateAsync(
        Guid userId,
        string externalJobId,
        JobSearchResult? fallbackSnapshot = null,
        CancellationToken cancellationToken = default);

    Task<List<SavedJobResponse>> GetAllForUserAsync(Guid userId);
    Task<bool> DeleteAsync(Guid userId, int id);
    Task<JobApplicationResponse?> AddToApplicationsAsync(Guid userId, int id);
}
