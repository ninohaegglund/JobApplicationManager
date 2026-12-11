using System.Security.Claims;
using JobApplicationManager.API.Data.Context;
using JobApplicationManager.API.Data.Entities;
using JobApplicationManager.API.Features.Dashboard;
using JobApplicationManager.API.Features.Dashboard.DTOs;
using JobApplicationManager.API.Features.Jobs.DTOs;
using JobApplicationManager.API.Features.Jobs.Services;
using JobApplicationManager.API.Features.Profile;
using JobApplicationManager.API.Features.Profile.DTOs;
using JobApplicationManager.API.Features.Profile.Interfaces;
using JobApplicationManager.API.Features.Profile.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Xunit;

namespace JobApplicationManager.Tests;

public class DashboardAndSeniorityTests
{
    [Theory]
    [InlineData("Senior .NET Developer", "", "")]
    [InlineData("Developer", "We require at least 5+ years of experience", "")]
    [InlineData("Developer", "", "5 års erfarenhet")]
    public void SeniorSignalsApplyPenaltyUnlessProfileShowsSeniorExperience(string headline, string description, string experience)
    {
        Assert.True(SeniorityScoring.IsSeniorFlagged(headline, description, experience));
        Assert.Equal(-70, SeniorityScoring.AdjustScore(0, true, false, false));
        Assert.Equal(0, SeniorityScoring.AdjustScore(0, true, true, false));
    }

    [Fact]
    public void JuniorSignalsBoostAndExcludeSeniorFiltersFlaggedListings()
    {
        Assert.True(SeniorityScoring.HasJuniorSignal("Vi välkomnar nyexaminerad eller junior utvecklare"));
        Assert.Equal(15, SeniorityScoring.AdjustScore(0, false, false, true));
        var jobs = new[]
        {
            new JobSearchResult { Id = "1", IsSeniorFlagged = true },
            new JobSearchResult { Id = "2", IsSeniorFlagged = false }
        };

        Assert.Single(SeniorityScoring.FilterSeniorListings(jobs, true));
        Assert.Equal(2, SeniorityScoring.FilterSeniorListings(jobs, false).Count);
    }

    [Fact]
    public async Task DashboardMissingKeyReturnsDeterministicThreeItemFallback()
    {
        var advisor = new GeminiJobAdvisorService(Options.Create(new GeminiOptions()), new MemoryCache(new MemoryCacheOptions()));
        var result = await advisor.GenerateDashboardInsightsAsync(new DashboardInsightsInputDto
        {
            StatusCounts = new Dictionary<string, int> { ["Applied"] = 4, ["Interview"] = 1 },
            ApplicationsLast7Days = 2,
            Profile = new UserProfileSummaryDto { TargetRoles = [".NET Developer"], TechnicalSkills = ["C#", "SQL"] }
        }, CancellationToken.None);

        Assert.False(result.IsAiGenerated);
        Assert.Equal(3, result.Insights.Count);
        Assert.Contains("4 applied", result.PipelineSummary);
        Assert.Contains("C#", result.Insights[2].Advice);
    }

    [Fact]
    public async Task DashboardCachesByUserAndRefreshBypassesCache()
    {
        var userId = Guid.NewGuid();
        await using var db = new DataContext(new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.JobApplications.Add(new JobApplication { UserId = userId, Status = "Applied", CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        var advisor = new CountingAdvisor();
        var cache = new MemoryCache(new MemoryCacheOptions());
        var controller = new DashboardController(db, advisor, cache);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "test"))
            }
        };

        await controller.Insights();
        await controller.Insights();
        Assert.Equal(1, advisor.CallCount);

        var restartedController = new DashboardController(db, advisor, new MemoryCache(new MemoryCacheOptions()));
        restartedController.ControllerContext = controller.ControllerContext;
        await restartedController.Insights();
        Assert.Equal(1, advisor.CallCount);

        await restartedController.Insights(refresh: true);
        Assert.Equal(2, advisor.CallCount);
    }

    private sealed class CountingAdvisor : IGeminiJobAdvisorService
    {
        public int CallCount { get; private set; }
        public Task<UserSkillProfileDto> ExtractProfileAsync(string scrubbedText, CancellationToken cancellationToken) => Task.FromResult(new UserSkillProfileDto());
        public Task<JobAnalysisDto> AnalyzeAsync(UserSkillProfileDto profile, string jobText, CancellationToken cancellationToken) => Task.FromResult(new JobAnalysisDto());
        public Task<DashboardInsightsDto> GenerateDashboardInsightsAsync(DashboardInsightsInputDto input, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(GeminiJobAdvisorService.FallbackDashboardInsights(input));
        }
    }
}
