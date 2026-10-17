using JobApplicationManager.API.Features.Jobs.DTOs;

namespace JobApplicationManager.API.Features.Jobs.Interfaces;

public interface IJobSearchService
{
    Task<JobSearchResponse> SearchAsync(JobSearchRequest request, CancellationToken cancellationToken = default);
    Task<JobSearchResult?> GetByIdAsync(string externalJobId, CancellationToken cancellationToken = default);
}
