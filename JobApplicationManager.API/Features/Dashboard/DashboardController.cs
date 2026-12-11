using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using JobApplicationManager.API.Data.Context;
using JobApplicationManager.API.Data.Entities;
using JobApplicationManager.API.Features.Dashboard.DTOs;
using JobApplicationManager.API.Features.Profile.Interfaces;
using JobApplicationManager.API.Features.Profile.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace JobApplicationManager.API.Features.Dashboard;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public sealed class DashboardController : ControllerBase
{
    private static readonly string[] TrackedStatuses = ["Saved", "Applied", "Interview", "Rejected", "Offer"];
    private static readonly JsonSerializerOptions CacheJsonOptions = new(JsonSerializerDefaults.Web);
    private readonly DataContext _db;
    private readonly IGeminiJobAdvisorService _advisor;
    private readonly IMemoryCache _cache;

    public DashboardController(DataContext db, IGeminiJobAdvisorService advisor, IMemoryCache cache)
    {
        _db = db;
        _advisor = advisor;
        _cache = cache;
    }

    [HttpPost("insights")]
    public async Task<ActionResult<DashboardInsightsDto>> Insights([FromQuery] bool refresh = false, CancellationToken cancellationToken = default)
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value;
        if (!Guid.TryParse(claim, out var userId)) return Unauthorized();

        var groupedCounts = await _db.JobApplications.AsNoTracking().Where(x => x.UserId == userId)
            .GroupBy(x => x.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var counts = TrackedStatuses.ToDictionary(status => status,
            status => groupedCounts.TryGetValue(status, out var count) ? count : 0,
            StringComparer.OrdinalIgnoreCase);

        var now = DateTime.UtcNow;
        var sevenDaysAgo = now.AddDays(-7);
        var thirtyDaysAgo = now.AddDays(-30);
        var recentCounts = await _db.JobApplications.AsNoTracking().Where(x => x.UserId == userId)
            .GroupBy(x => new
            {
                Last7 = x.CreatedAt >= sevenDaysAgo || x.UpdatedAt >= sevenDaysAgo,
                Last30 = x.CreatedAt >= thirtyDaysAgo || x.UpdatedAt >= thirtyDaysAgo
            })
            .Select(group => new { group.Key.Last7, group.Key.Last30, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var last7 = recentCounts.Where(x => x.Last7).Sum(x => x.Count);
        var last30 = recentCounts.Where(x => x.Last30).Sum(x => x.Count);

        var profile = await _db.UserSkillProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        var safeProfile = new UserProfileSummaryDto
        {
            TargetRoles = ScrubLines(profile?.TargetRoles),
            TechnicalSkills = ScrubLines(profile?.TechnicalSkills),
            ProjectsAndExperience = PiiScrubber.Scrub(profile?.ProjectsAndExperience ?? string.Empty),
            PreferredLocations = ScrubLines(profile?.PreferredLocations),
            Languages = ScrubLines(profile?.Languages)
        };
        var input = new DashboardInsightsInputDto
        {
            StatusCounts = counts,
            ApplicationsLast7Days = last7,
            ApplicationsLast30Days = last30,
            Profile = safeProfile
        };
        var hashPayload = JsonSerializer.Serialize(new { counts, last7, last30, ProfileUpdatedAt = profile?.UpdatedAt });
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hashPayload)));
        var cacheKey = $"dashboard-insights:{userId:N}:{hash}";
        if (!refresh && _cache.TryGetValue<DashboardInsightsDto>(cacheKey, out var cached) && cached is not null)
            return Ok(cached);

        if (!refresh)
        {
            var saved = await _db.DashboardInsightCaches.SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);
            if (saved is not null)
            {
                try
                {
                    var savedInsights = JsonSerializer.Deserialize<DashboardInsightsDto>(saved.ResponseJson, CacheJsonOptions);
                    if (savedInsights is not null)
                    {
                        _cache.Set(cacheKey, savedInsights, TimeSpan.FromHours(6));
                        return Ok(savedInsights);
                    }
                }
                catch (JsonException)
                {
                    // Regenerate if an old or incomplete cache entry cannot be read.
                }
            }
        }

        var result = await _advisor.GenerateDashboardInsightsAsync(input, cancellationToken);
        _cache.Set(cacheKey, result, TimeSpan.FromHours(6));
        var storedResult = await _db.DashboardInsightCaches.SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (storedResult is null)
        {
            _db.DashboardInsightCaches.Add(new DashboardInsightCache
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                StatsProfileHash = hash,
                ResponseJson = JsonSerializer.Serialize(result, CacheJsonOptions),
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            storedResult.StatsProfileHash = hash;
            storedResult.ResponseJson = JsonSerializer.Serialize(result, CacheJsonOptions);
            storedResult.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(result);
    }

    private static string[] ScrubLines(string? value) => (value ?? string.Empty)
        .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(PiiScrubber.Scrub)
        .Where(x => !string.IsNullOrWhiteSpace(x))
        .ToArray();
}
