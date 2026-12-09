using JobApplicationManager.API.Data.Context;
using JobApplicationManager.API.Data.Entities;
using JobApplicationManager.API.Features.Profile.DTOs;
using JobApplicationManager.API.Features.Profile.Interfaces;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;

namespace JobApplicationManager.API.Features.Profile.Services;

public class UserSkillProfileService : IUserSkillProfileService
{
    private readonly DataContext _context;
    private readonly IGeminiJobAdvisorService _advisor;
    private readonly IWebHostEnvironment _environment;

    public UserSkillProfileService(DataContext context, IGeminiJobAdvisorService advisor, IWebHostEnvironment environment)
    {
        _context = context;
        _advisor = advisor;
        _environment = environment;
    }

    public async Task<UserSkillProfileDto> GetAsync(Guid userId)
    {
        var entity = await _context.UserSkillProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId);
        return entity is null ? new UserSkillProfileDto() : Map(entity);
    }

    public async Task<UserSkillProfileDto> SaveAsync(Guid userId, UserSkillProfileDto profile)
    {
        var entity = await _context.UserSkillProfiles.FirstOrDefaultAsync(x => x.UserId == userId);
        if (entity is null)
        {
            entity = new UserSkillProfile { Id = Guid.NewGuid(), UserId = userId };
            _context.UserSkillProfiles.Add(entity);
        }
        entity.Headline = Limit(profile.Headline, 300);
        entity.TargetRoles = Join(profile.TargetRoles, 2000);
        entity.TechnicalSkills = Join(profile.TechnicalSkills, 5000);
        entity.ProjectsAndExperience = Limit(profile.ProjectsAndExperience, 12000);
        entity.PreferredLocations = Join(profile.PreferredLocations, 2000);
        entity.Languages = Join(profile.Languages, 1000);
        entity.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return Map(entity);
    }

    public async Task<UserSkillProfileDto?> ImportPdfAsync(Guid userId, ImportPdfRequest request, CancellationToken cancellationToken)
    {
        if ((request.File is null) == !request.FileId.HasValue)
            throw new ArgumentException("Provide exactly one PDF file or an uploaded file ID.");
        byte[] bytes;
        if (request.File is not null)
        {
            if (request.File.Length == 0 || request.File.Length > 10 * 1024 * 1024)
                throw new ArgumentException("PDF must be between 1 byte and 10 MB.");
            if (!string.Equals(Path.GetExtension(request.File.FileName), ".pdf", StringComparison.OrdinalIgnoreCase) ||
                request.File.ContentType != "application/pdf")
                throw new ArgumentException("Only PDF files are allowed.");
            await using var memory = new MemoryStream();
            await request.File.CopyToAsync(memory, cancellationToken);
            bytes = memory.ToArray();
        }
        else
        {
            var file = await _context.CvDocuments.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.FileId && x.UserId == userId, cancellationToken);
            if (file is null) return null;
            if (file.ContentType != "application/pdf" || !file.OriginalFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The selected uploaded file is not a PDF.");
            if (!File.Exists(file.FilePath)) return null;
            var fullPath = Path.GetFullPath(file.FilePath);
            var allowed = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "Storage", "CvDocuments", userId.ToString()));
            if (!string.Equals(Path.GetDirectoryName(fullPath), allowed, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Stored PDF path is outside the user's upload directory.");
            if (new FileInfo(fullPath).Length > 10 * 1024 * 1024) throw new ArgumentException("PDF must not exceed 10 MB.");
            bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken);
        }

        string text;
        using (var stream = new MemoryStream(bytes, writable: false))
        using (var document = PdfDocument.Open(stream))
            text = string.Join("\n", document.GetPages().Select(page => page.Text));
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("No readable text was found in the PDF.");
        var scrubbedText = PiiScrubber.Scrub(text);
        if (string.IsNullOrWhiteSpace(scrubbedText))
            throw new ArgumentException("No CV content remained after removing contact details. Try a text-based PDF with profile details below its contact header.");
        return await _advisor.ExtractProfileAsync(scrubbedText, cancellationToken);
    }

    public async Task<JobAnalysisDto?> AnalyzeApplicationAsync(Guid userId, int applicationId, CancellationToken cancellationToken)
    {
        var application = await _context.JobApplications.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == applicationId && x.UserId == userId, cancellationToken);
        if (application is null) return null;
        if (string.IsNullOrWhiteSpace(application.Description)) throw new ArgumentException("The application has no job description.");
        return await _advisor.AnalyzeAsync(await GetAsync(userId), application.Description, cancellationToken);
    }

    public async Task<JobAnalysisDto?> AnalyzeJobAsync(Guid userId, string jobText, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(jobText)) throw new ArgumentException("Job text is required.");
        return await _advisor.AnalyzeAsync(await GetAsync(userId), jobText, cancellationToken);
    }

    private static UserSkillProfileDto Map(UserSkillProfile x) => new()
    {
        Headline = x.Headline, TargetRoles = Split(x.TargetRoles), TechnicalSkills = Split(x.TechnicalSkills),
        ProjectsAndExperience = x.ProjectsAndExperience, PreferredLocations = Split(x.PreferredLocations),
        Languages = Split(x.Languages), UpdatedAt = x.UpdatedAt
    };
    private static string[] Split(string value) => value.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    private static string Join(IEnumerable<string>? values, int maxLength) => Limit(string.Join("\n", (values ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)), maxLength);
    private static string Limit(string? value, int max)
    {
        var text = (value ?? string.Empty).Trim();
        return text.Length > max ? text[..max] : text;
    }
}
