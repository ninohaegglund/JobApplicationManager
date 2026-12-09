using JobApplicationManager.API.Data.Context;
using JobApplicationManager.API.Features.Profile;
using JobApplicationManager.API.Features.Profile.DTOs;
using JobApplicationManager.API.Features.Profile.Interfaces;
using JobApplicationManager.API.Features.Profile.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace JobApplicationManager.Tests;

public class ProfileFeatureTests
{
    [Fact]
    public void ScrubberRemovesContactDetailsAndSkipsHeader()
    {
        var scrubbed = PiiScrubber.Scrub("Alex Example\nalex@example.com\n+46 70 123 45 67\nlinkedin.com/in/alex\nSenior .NET developer\nStockholm 123 45");
        Assert.DoesNotContain("Alex Example", scrubbed);
        Assert.DoesNotContain("alex@example.com", scrubbed);
        Assert.DoesNotContain("linkedin.com", scrubbed);
        Assert.DoesNotContain("123 45", scrubbed);
        Assert.Contains("Senior .NET developer", scrubbed);
    }

    [Fact]
    public void ScrubberPreservesCompactPdfTextInsteadOfDroppingTheWholePage()
    {
        var scrubbed = PiiScrubber.Scrub("Alex Example alex@example.com Senior .NET developer C# ASP.NET Core React");

        Assert.DoesNotContain("alex@example.com", scrubbed);
        Assert.Contains("Senior .NET developer", scrubbed);
        Assert.Contains("ASP.NET Core", scrubbed);
    }

    [Fact]
    public async Task ProfileCrudIsIsolatedByUser()
    {
        await using var db = CreateContext();
        var memory = new MemoryCache(new MemoryCacheOptions());
        var advisor = new GeminiJobAdvisorService(Options.Create(new GeminiOptions()), memory);
        var environment = new TestWebHostEnvironment();
        var service = new UserSkillProfileService(db, advisor, environment);
        var firstUser = Guid.NewGuid();
        var otherUser = Guid.NewGuid();

        await service.SaveAsync(firstUser, new UserSkillProfileDto { Headline = "Developer", TechnicalSkills = ["C#", "React"] });
        var first = await service.GetAsync(firstUser);
        var other = await service.GetAsync(otherUser);

        Assert.Equal("Developer", first.Headline);
        Assert.Equal(new[] { "C#", "React" }, first.TechnicalSkills);
        Assert.Null(other.UpdatedAt);
        Assert.Empty(other.TechnicalSkills);
    }

    [Fact]
    public async Task MissingGeminiKeyUsesDeterministicFallback()
    {
        var advisor = new GeminiJobAdvisorService(
            Options.Create(new GeminiOptions { ApiKey = null }),
            new MemoryCache(new MemoryCacheOptions()));
        var profile = new UserSkillProfileDto { UpdatedAt = DateTime.UtcNow, TechnicalSkills = ["C#", "ASP.NET Core"] };

        var draft = await advisor.ExtractProfileAsync("C# ASP.NET Core TypeScript", CancellationToken.None);
        var match = await advisor.AnalyzeAsync(profile, "Role requires C# and React", CancellationToken.None);

        Assert.Contains("C#", draft.TechnicalSkills);
        Assert.Contains("ASP.NET Core", draft.TechnicalSkills);
        Assert.False(match.IsAiGenerated);
        Assert.Contains("C#", match.MatchingSkills);
        Assert.Contains("React", match.MissingOrGapSkills);
    }

    [Fact]
    public async Task MissingGeminiKeyDraftsRolesExperienceAndLanguages()
    {
        var advisor = new GeminiJobAdvisorService(
            Options.Create(new GeminiOptions()),
            new MemoryCache(new MemoryCacheOptions()));
        var cvText = """
            Full-Stack Developer
            Projects
            Job tracker: Built a C# and ASP.NET Core application with a React interface.
            Experience
            Software developer intern, delivered REST API features and worked with SQL Server.
            Languages
            Swedish, English
            Education
            Computer science
            """;

        var draft = await advisor.ExtractProfileAsync(cvText, CancellationToken.None);

        Assert.Equal("Full-Stack Developer", draft.Headline);
        Assert.Contains("Full-Stack Developer", draft.TargetRoles);
        Assert.Contains("Job tracker", draft.ProjectsAndExperience);
        Assert.Contains("Software developer intern", draft.ProjectsAndExperience);
        Assert.DoesNotContain("Computer science", draft.ProjectsAndExperience);
        Assert.Contains("Swedish", draft.Languages);
        Assert.Contains("English", draft.Languages);
    }

    [Fact]
    public async Task FailedGeminiRequestUsesDeterministicFallback()
    {
        var advisor = new GeminiJobAdvisorService(
            Options.Create(new GeminiOptions { ApiKey = "configured-but-unavailable" }),
            new MemoryCache(new MemoryCacheOptions()));
        var profile = new UserSkillProfileDto { UpdatedAt = DateTime.UtcNow, TechnicalSkills = ["C#"] };
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var result = await advisor.AnalyzeAsync(profile, "Job requires C# and React", cancellation.Token);

        Assert.False(result.IsAiGenerated);
        Assert.Contains("C#", result.MatchingSkills);
        Assert.Contains("React", result.MissingOrGapSkills);
    }

    private static DataContext CreateContext() => new(new DbContextOptionsBuilder<DataContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private sealed class TestWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = Path.GetTempPath();
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
