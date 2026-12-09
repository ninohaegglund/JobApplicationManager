using JobApplicationManager.API.Data.Context;
using JobApplicationManager.API.Data.Entities;
using JobApplicationManager.API.Features.Applications.DTOs;
using JobApplicationManager.API.Features.Applications.Interfaces;
using JobApplicationManager.API.Features.Exports;
using JobApplicationManager.API.Features.Notifications.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JobApplicationManager.API.Features.Applications.Services;

public class JobApplicationService : IJobApplicationService
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private readonly DataContext _context;
    private readonly INotificationService _notificationService;

    public JobApplicationService(DataContext context, INotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public async Task<JobApplicationResponse> CreateAsync(Guid userId, CreateJobApplicationRequest request)
    {
        var entity = new JobApplication
        {
            UserId = userId,
            CompanyName = request.CompanyName,
            RoleTitle = request.RoleTitle,
            Notes = request.Notes,
            ExternalJobId = request.ExternalJobId,
            SourceUrl = request.SourceUrl,
            ApplicationUrl = request.ApplicationUrl,
            Description = request.Description,
            Location = request.Location,
            PublishedAt = request.PublishedAt,
            ApplicationDeadline = request.ApplicationDeadline,
            Status = string.IsNullOrWhiteSpace(request.Status) ? "Draft" : request.Status,
            ApplicationQuality = request.ApplicationQuality,
            CreatedAt = DateTime.UtcNow
        };

        _context.JobApplications.Add(entity);
        await _context.SaveChangesAsync();

        return MapToResponse(entity);
    }

    public async Task<bool> UpdateAsync(Guid userId, int id, CreateJobApplicationRequest request)
    {
        var application = await _context.JobApplications
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (application is null) return false;

        var nextStatus = string.IsNullOrWhiteSpace(request.Status) ? "Draft" : request.Status.Trim();
        var statusChanged = !string.Equals(application.Status, nextStatus, StringComparison.Ordinal);
        application.CompanyName = request.CompanyName.Trim();
        application.RoleTitle = request.RoleTitle.Trim();
        application.Status = nextStatus;
        application.ApplicationQuality = request.ApplicationQuality;
        application.Notes = request.Notes;
        application.ExternalJobId = NullIfWhiteSpace(request.ExternalJobId);
        application.SourceUrl = NullIfWhiteSpace(request.SourceUrl);
        application.ApplicationUrl = NullIfWhiteSpace(request.ApplicationUrl);
        application.Description = NullIfWhiteSpace(request.Description);
        application.Location = NullIfWhiteSpace(request.Location);
        application.PublishedAt = request.PublishedAt;
        application.ApplicationDeadline = request.ApplicationDeadline;
        application.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        if (statusChanged)
        {
            await _notificationService.CreateApplicationUpdatedAsync(
                userId,
                application.Id,
                application.CompanyName,
                application.RoleTitle,
                application.Status);
        }
        return true;
    }

    public async Task<List<JobApplicationResponse>> GetAllForUserAsync(Guid userId, string? search = null)
    {
        var query = _context.JobApplications
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();

            query = query.Where(x =>
                x.CompanyName.Contains(searchTerm) ||
                x.RoleTitle.Contains(searchTerm));
        }

        var applications = await query
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return applications
            .Select(MapToResponse)
            .ToList();
    }

    public async Task<JobApplicationResponse?> GetByIdAsync(Guid userId, int id)
    {
        var application = await _context.JobApplications
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

        if (application is null)
        {
            return null;
        }

        return MapToResponse(application);
    }

    public async Task<JobApplicationsExportFile> ExportToExcelAsync(Guid userId)
    {
        var applications = await _context.JobApplications
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new JobApplicationResponse
            {
                Id = x.Id,
                CompanyName = x.CompanyName,
                RoleTitle = x.RoleTitle,
                Status = x.Status,
                ApplicationQuality = x.ApplicationQuality,
                Notes = x.Notes,
                ExternalJobId = x.ExternalJobId,
                SourceUrl = x.SourceUrl,
                ApplicationUrl = x.ApplicationUrl,
                Description = x.Description,
                Location = x.Location,
                PublishedAt = x.PublishedAt,
                ApplicationDeadline = x.ApplicationDeadline,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync();

        return new JobApplicationsExportFile
        {
            Content = JobApplicationsExcelExporter.CreateWorkbook(applications),
            ContentType = ExcelContentType,
            FileName = $"job-applications-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx"
        };
    }

    public async Task<bool> UpdateStatusAsync(Guid userId, int id, UpdateApplicationStatusRequest request)
    {
        var application = await _context.JobApplications
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

        if (application is null)
        {
            return false;
        }

        var newStatus = request.Status.Trim();
        var statusChanged = !string.Equals(application.Status, newStatus, StringComparison.Ordinal);

        application.Status = newStatus;
        if (request.ApplicationQuality.HasValue)
        {
            application.ApplicationQuality = request.ApplicationQuality.Value;
        }

        application.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        if (statusChanged)
        {
            await _notificationService.CreateApplicationUpdatedAsync(
                userId,
                application.Id,
                application.CompanyName,
                application.RoleTitle,
                application.Status);
        }

        return true;
    }

    public async Task<bool> UpdateNotesAsync(Guid userId, int id, UpdateApplicationNotesRequest request)
    {
        var application = await _context.JobApplications
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

        if (application is null)
        {
            return false;
        }

        application.Notes = request.Notes;
        application.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> DeleteAsync(Guid userId, int id)
    {
        var application = await _context.JobApplications
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

        if (application is null)
        {
            return false;
        }

        _context.JobApplications.Remove(application);
        await _context.SaveChangesAsync();

        return true;
    }

    private static JobApplicationResponse MapToResponse(JobApplication entity)
    {
        return new JobApplicationResponse
        {
            Id = entity.Id,
            CompanyName = entity.CompanyName,
            RoleTitle = entity.RoleTitle,
            Status = entity.Status,
            ApplicationQuality = entity.ApplicationQuality,
            Notes = entity.Notes,
            ExternalJobId = entity.ExternalJobId,
            SourceUrl = entity.SourceUrl,
            ApplicationUrl = entity.ApplicationUrl,
            Description = entity.Description,
            Location = entity.Location,
            PublishedAt = entity.PublishedAt,
            ApplicationDeadline = entity.ApplicationDeadline,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
