using System.Text.Json;
using JobApplicationManager.API.Data.Context;
using JobApplicationManager.API.Data.Entities;
using JobApplicationManager.API.Features.Applications.DTOs;
using JobApplicationManager.API.Features.Applications.Interfaces;
using JobApplicationManager.API.Features.Jobs.Interfaces;
using JobApplicationManager.API.Features.Jobs.DTOs;
using JobApplicationManager.API.Features.SavedJobs.DTOs;
using JobApplicationManager.API.Features.SavedJobs.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationManager.API.Features.SavedJobs.Services;

public class SavedJobService : ISavedJobService
{
    private readonly DataContext _context;
    private readonly IJobSearchService _jobSearchService;
    private readonly IJobApplicationService _jobApplicationService;

    public SavedJobService(
        DataContext context,
        IJobSearchService jobSearchService,
        IJobApplicationService jobApplicationService)
    {
        _context = context;
        _jobSearchService = jobSearchService;
        _jobApplicationService = jobApplicationService;
    }

    public async Task<SavedJobResponse?> CreateAsync(
        Guid userId,
        string externalJobId,
        JobSearchResult? fallbackSnapshot = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedId = externalJobId.Trim();
        var existing = await _context.SavedJobs
            .FirstOrDefaultAsync(
                x => x.UserId == userId && x.ExternalJobId == normalizedId,
                cancellationToken);

        if (existing is not null)
        {
            return MapToResponse(existing);
        }

        var job = await _jobSearchService.GetByIdAsync(normalizedId, cancellationToken);
        if (job is null)
        {
            job = fallbackSnapshot;
            if (job is null)
            {
                return null;
            }
        }

        var entity = new SavedJob
        {
            UserId = userId,
            ExternalJobId = string.IsNullOrWhiteSpace(job.Id) ? normalizedId : job.Id,
            Headline = job.Headline,
            EmployerName = job.EmployerName,
            Location = job.Location,
            Region = job.Region,
            Description = job.Description,
            DescriptionFormatted = job.DescriptionFormatted,
            EmploymentType = job.EmploymentType,
            WorkingHoursType = job.WorkingHoursType,
            ScopeOfWorkMin = job.ScopeOfWorkMin,
            ScopeOfWorkMax = job.ScopeOfWorkMax,
            Remote = job.Remote,
            PublishedAt = job.PublishedAt,
            ApplicationDeadline = job.ApplicationDeadline,
            WebpageUrl = job.WebpageUrl,
            ApplicationUrl = job.ApplicationUrl,
            MatchScore = job.MatchScore,
            MatchReasonsJson = JsonSerializer.Serialize(job.MatchReasons),
            CreatedAt = DateTime.UtcNow
        };

        _context.SavedJobs.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToResponse(entity);
    }

    public async Task<List<SavedJobResponse>> GetAllForUserAsync(Guid userId)
    {
        var savedJobs = await _context.SavedJobs
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return savedJobs.Select(MapToResponse).ToList();
    }

    public async Task<bool> DeleteAsync(Guid userId, int id)
    {
        var savedJob = await _context.SavedJobs
            .FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id);

        if (savedJob is null)
        {
            return false;
        }

        _context.SavedJobs.Remove(savedJob);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<JobApplicationResponse?> AddToApplicationsAsync(Guid userId, int id)
    {
        var savedJob = await _context.SavedJobs
            .FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id);

        if (savedJob is null)
        {
            return null;
        }

        if (savedJob.JobApplicationId.HasValue)
        {
            var existingApplication = await _jobApplicationService.GetByIdAsync(
                userId,
                savedJob.JobApplicationId.Value);

            if (existingApplication is not null)
            {
                return existingApplication;
            }

            savedJob.JobApplicationId = null;
        }

        var application = await _jobApplicationService.CreateAsync(userId, new CreateJobApplicationRequest
        {
            CompanyName = string.IsNullOrWhiteSpace(savedJob.EmployerName)
                ? "Okänd arbetsgivare"
                : savedJob.EmployerName,
            RoleTitle = string.IsNullOrWhiteSpace(savedJob.Headline)
                ? "Jobb från JobTech"
                : savedJob.Headline,
            Status = "Applied",
            ExternalJobId = savedJob.ExternalJobId,
            SourceUrl = savedJob.WebpageUrl,
            ApplicationUrl = savedJob.ApplicationUrl,
            Description = savedJob.Description,
            Location = savedJob.Location,
            PublishedAt = savedJob.PublishedAt,
            ApplicationDeadline = savedJob.ApplicationDeadline,
            Notes = "Skapad från en sparad JobTech-annons."
        });

        savedJob.JobApplicationId = application.Id;
        await _context.SaveChangesAsync();

        return application;
    }

    private static SavedJobResponse MapToResponse(SavedJob entity)
    {
        return new SavedJobResponse
        {
            Id = entity.Id,
            ExternalJobId = entity.ExternalJobId,
            Headline = entity.Headline,
            EmployerName = entity.EmployerName,
            Location = entity.Location,
            Region = entity.Region,
            Description = entity.Description,
            DescriptionFormatted = entity.DescriptionFormatted,
            EmploymentType = entity.EmploymentType,
            WorkingHoursType = entity.WorkingHoursType,
            ScopeOfWorkMin = entity.ScopeOfWorkMin,
            ScopeOfWorkMax = entity.ScopeOfWorkMax,
            Remote = entity.Remote,
            PublishedAt = entity.PublishedAt,
            ApplicationDeadline = entity.ApplicationDeadline,
            WebpageUrl = entity.WebpageUrl,
            ApplicationUrl = entity.ApplicationUrl,
            MatchScore = entity.MatchScore,
            MatchReasons = DeserializeReasons(entity.MatchReasonsJson),
            JobApplicationId = entity.JobApplicationId,
            CreatedAt = entity.CreatedAt
        };
    }

    private static IReadOnlyCollection<string> DeserializeReasons(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<string>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }
        catch (JsonException)
        {
            return Array.Empty<string>();
        }
    }
}
