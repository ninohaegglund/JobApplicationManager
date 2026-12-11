using JobApplicationManager.API.Features.Profile.DTOs;
using JobApplicationManager.API.Features.Jobs.DTOs;

namespace JobApplicationManager.API.Features.Jobs.Services;

public static class SeniorityScoring
{
    public const int SeniorPenalty = 70;
    public const int JuniorBoost = 15;
    public const string SeniorReason = "Kräver längre erfarenhet";

    private static readonly string[] SeniorSignals =
    [
        "senior", "tech lead", "technical lead", "arkitekt", "architect",
        "5 års erfarenhet", "minst 4 år", "minst 5 år", "4+ år", "5+ år",
        "3+ years", "5+ years"
    ];

    private static readonly string[] JuniorSignals =
        ["junior", "nyexaminerad", "trainee", "ingångsroll", "0-2 år"];

    public static bool IsSeniorFlagged(string? headline, string? description, string? experienceRequired)
    {
        var text = Normalize(string.Join(' ', headline, description, experienceRequired));
        return SeniorSignals.Any(signal => text.Contains(Normalize(signal), StringComparison.OrdinalIgnoreCase));
    }

    public static int AdjustScore(int score, bool seniorFlagged, bool hasSeniorExperience, bool juniorFriendly)
    {
        if (seniorFlagged && !hasSeniorExperience) score -= SeniorPenalty;
        if (juniorFriendly) score += JuniorBoost;
        return score;
    }

    public static bool HasJuniorSignal(string? text)
    {
        var normalized = Normalize(text);
        return JuniorSignals.Any(signal => normalized.Contains(Normalize(signal), StringComparison.OrdinalIgnoreCase));
    }

    public static IReadOnlyList<JobSearchResult> FilterSeniorListings(IEnumerable<JobSearchResult> listings, bool excludeSenior) =>
        (excludeSenior ? listings.Where(job => !job.IsSeniorFlagged) : listings).ToList();

    public static bool ProfileIndicatesSeniorExperience(UserSkillProfileDto profile)
    {
        var text = Normalize(string.Join(' ', profile.Headline, string.Join(' ', profile.TargetRoles), profile.ProjectsAndExperience));
        return SeniorSignals.Any(signal => text.Contains(Normalize(signal), StringComparison.OrdinalIgnoreCase)) ||
               System.Text.RegularExpressions.Regex.IsMatch(text, @"\b(?:4|5|6|7|8|9|10)\+?\s*(?:years?|år)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }

    private static string Normalize(string? value) => (value ?? string.Empty).Trim().ToLowerInvariant()
        .Replace("Ã¥", "å", StringComparison.Ordinal).Replace("Ã¤", "ä", StringComparison.Ordinal).Replace("Ã¶", "ö", StringComparison.Ordinal);
}
