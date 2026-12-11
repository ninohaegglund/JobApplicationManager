using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JobApplicationManager.API.Features.Jobs.DTOs;
using JobApplicationManager.API.Features.Jobs.Interfaces;
using Microsoft.Extensions.Options;

namespace JobApplicationManager.API.Features.Jobs.Services;

public class JobSearchService : IJobSearchService
{
    private const int MaxLimit = 100;
    private readonly HttpClient _httpClient;
    private readonly JobSearchApiOptions _options;

    public JobSearchService(HttpClient httpClient, IOptions<JobSearchApiOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<JobSearchResult?> GetByIdAsync(
        string externalJobId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(externalJobId))
        {
            throw new ArgumentException("A job id is required.", nameof(externalJobId));
        }

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"ad/{Uri.EscapeDataString(externalJobId.Trim())}");

        httpRequest.Headers.Accept.ParseAdd("application/json");
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            httpRequest.Headers.TryAddWithoutValidation("api-key", _options.ApiKey);
        }

        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new JobSearchApiException(response.StatusCode, body);
        }

        var ad = await response.Content.ReadFromJsonAsync<JobTechAd>(
            cancellationToken: cancellationToken);

        return ad is null ? null : MapAd(ad, new JobSearchRequest());
    }

    public async Task<JobSearchResponse> SearchAsync(
        JobSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var limit = Math.Clamp(request.Limit, 1, MaxLimit);
        var offset = Math.Max(request.Offset, 0);
        var locations = request.Locations
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (locations.Count == 0)
        {
            locations.Add(string.Empty);
        }

        var jobs = new List<JobSearchResult>();
        var total = 0;

        foreach (var location in locations)
        {
            var query = BuildQuery(request, location);
            var response = await SearchJobTechAsync(query, request, offset, limit, cancellationToken);

            total += response.Total;
            jobs.AddRange(response.Jobs);
        }

        var distinctJobs = jobs
            .GroupBy(x => string.IsNullOrWhiteSpace(x.Id) ? x.WebpageUrl ?? x.Headline : x.Id,
                StringComparer.OrdinalIgnoreCase)
            .Select(x => x.OrderByDescending(job => job.MatchScore).First())
            .OrderByDescending(x => x.MatchScore)
            .ThenByDescending(x => x.PublishedAt)
            .Take(limit)
            .ToList();

        return new JobSearchResponse
        {
            Total = total,
            Returned = distinctJobs.Count,
            Jobs = distinctJobs
        };
    }

    private async Task<JobTechSearchResult> SearchJobTechAsync(
        string query,
        JobSearchRequest request,
        int offset,
        int limit,
        CancellationToken cancellationToken)
    {
        var parameters = new List<string>
        {
            $"q={Uri.EscapeDataString(query)}",
            $"offset={offset}",
            $"limit={limit}"
        };

        if (!string.IsNullOrWhiteSpace(request.Sort))
        {
            parameters.Add($"sort={Uri.EscapeDataString(request.Sort)}");
        }

        if (request.Remote.HasValue)
        {
            parameters.Add($"remote={request.Remote.Value.ToString().ToLowerInvariant()}");
        }

        if (!string.IsNullOrWhiteSpace(request.PublishedAfter))
        {
            parameters.Add($"published-after={Uri.EscapeDataString(request.PublishedAfter)}");
        }

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"search?{string.Join('&', parameters)}");

        httpRequest.Headers.Accept.ParseAdd("application/json");
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            httpRequest.Headers.TryAddWithoutValidation("api-key", _options.ApiKey);
        }

        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new JobSearchApiException(response.StatusCode, body);
        }

        var payload = await response.Content.ReadFromJsonAsync<JobTechSearchResponse>(
            cancellationToken: cancellationToken);

        if (payload is null)
        {
            return new JobTechSearchResult();
        }

        var mappedJobs = payload.Hits
            .Select(ad => MapAd(ad, request))
            .Where(ad => ad is not null)
            .Cast<JobSearchResult>()
            .ToList();

        mappedJobs = SeniorityScoring.FilterSeniorListings(mappedJobs, request.ExcludeSenior).ToList();

        return new JobTechSearchResult
        {
            Total = request.ExcludeSenior ? mappedJobs.Count : payload.Total?.Value ?? mappedJobs.Count,
            Jobs = mappedJobs
        };
    }

    private static string BuildQuery(JobSearchRequest request, string location)
    {
        var terms = new List<string>();

        AddTerms(terms, request.Q);
        AddTerms(terms, request.Roles);
        AddTerms(terms, request.Keywords);
        AddEmploymentTypeQueryTerm(terms, request.EmploymentType);
        AddTerms(terms, location);

        return string.Join(' ', terms);
    }

    private static void AddEmploymentTypeQueryTerm(List<string> terms, string? employmentType)
    {
        if (string.IsNullOrWhiteSpace(employmentType))
        {
            return;
        }

        var queryTerm = Normalize(employmentType) switch
        {
            "parttime" or "deltid" => "deltid",
            "fulltime" or "heltid" => "heltid",
            "temporary" or "temporaryjob" or "tillfalligt" or "vikariat" => "vikariat",
            _ => employmentType.Trim()
        };

        AddTerms(terms, queryTerm);
    }

    private static JobSearchResult MapAd(JobTechAd ad, JobSearchRequest request)
    {
        var description = string.Join(
            Environment.NewLine,
            new[]
            {
                ad.Description?.Text,
                ad.Needs,
                ad.Requirements,
                ad.Conditions
            }.Where(x => !string.IsNullOrWhiteSpace(x)));

        var searchableText = string.Join(' ',
            ad.Headline,
            ad.Employer?.Name,
            ad.WorkplaceAddress?.Municipality,
            ad.WorkplaceAddress?.City,
            ad.WorkplaceAddress?.Region,
            description,
            ad.EmploymentType?.Label,
            ad.WorkingHoursType?.Label);

        var normalizedSearchableText = Normalize(searchableText);
        var score = 0;
        var reasons = new List<string>();

        foreach (var role in request.Roles.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            if (Contains(normalizedSearchableText, role))
            {
                score += 30;
                reasons.Add($"Matchar roll: {role}");
            }
        }

        foreach (var keyword in request.Keywords.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            if (Contains(normalizedSearchableText, keyword))
            {
                score += 15;
                reasons.Add($"Innehåller: {keyword}");
            }
        }

        foreach (var location in request.Locations.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            if (Contains(normalizedSearchableText, location))
            {
                score += 10;
                reasons.Add($"Matchar ort: {location}");
            }
        }

        if (request.Remote == true && ad.Remote == true)
        {
            score += 10;
            reasons.Add("Distansarbete");
        }

        if (MatchesEmploymentType(ad, request.EmploymentType))
        {
            score += 15;
            reasons.Add($"Matchar anställningstyp: {request.EmploymentType}");
        }

        foreach (var excludedKeyword in request.ExcludedKeywords.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            if (Contains(normalizedSearchableText, excludedKeyword))
            {
                score -= 25;
                reasons.Add($"Minus för uteslutet ord: {excludedKeyword}");
            }
        }

        if (ad.PublishedAt.HasValue && ad.PublishedAt.Value >= DateTimeOffset.UtcNow.AddDays(-7))
        {
            score += 5;
            reasons.Add("Publicerad senaste veckan");
        }

        var experienceRequired = ad.ExperienceRequired.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null
            ? string.Empty
            : ad.ExperienceRequired.ToString();
        var seniorFlagged = SeniorityScoring.IsSeniorFlagged(ad.Headline, description, experienceRequired);
        var juniorFriendly = new[] { ad.Headline, description, experienceRequired }
            .Any(text => SeniorityScoring.HasJuniorSignal(text));
        score = SeniorityScoring.AdjustScore(score, seniorFlagged, request.UserHasSeniorExperience, juniorFriendly);
        if (seniorFlagged && !request.UserHasSeniorExperience)
            reasons.Add(SeniorityScoring.SeniorReason);
        if (juniorFriendly)
            reasons.Add("Passar junior/nyexaminerad");

        return new JobSearchResult
        {
            Id = ad.Id ?? string.Empty,
            Headline = ad.Headline ?? string.Empty,
            EmployerName = ad.Employer?.Name ?? string.Empty,
            Location = ad.WorkplaceAddress?.Municipality ?? ad.WorkplaceAddress?.City,
            Region = ad.WorkplaceAddress?.Region,
            Description = ad.Description?.Text,
            DescriptionFormatted = ad.Description?.TextFormatted,
            EmploymentType = ad.EmploymentType?.Label,
            WorkingHoursType = ad.WorkingHoursType?.Label,
            ScopeOfWorkMin = ad.ScopeOfWork?.Min,
            ScopeOfWorkMax = ad.ScopeOfWork?.Max,
            Remote = ad.Remote,
            PublishedAt = ad.PublishedAt,
            ApplicationDeadline = ad.ApplicationDeadline,
            WebpageUrl = ad.WebpageUrl,
            ApplicationUrl = ad.ApplicationDetails?.Url,
            MatchScore = score,
            MatchReasons = reasons,
            IsSeniorFlagged = seniorFlagged
        };
    }

    private static bool MatchesEmploymentType(JobTechAd ad, string? requestedType)
    {
        if (string.IsNullOrWhiteSpace(requestedType))
        {
            return false;
        }

        var text = Normalize(string.Join(' ',
            ad.EmploymentType?.Label,
            ad.WorkingHoursType?.Label,
            ad.Conditions,
            ad.Description?.Text));

        var normalizedRequest = Normalize(requestedType).Replace("-", string.Empty);
        var terms = normalizedRequest switch
        {
            "parttime" or "deltid" => new[] { "deltid", "part time", "parttime" },
            "fulltime" or "heltid" => new[] { "heltid", "full time", "fulltime" },
            "temporary" or "temporaryjob" or "tillfalligt" or "vikariat" =>
                new[] { "tillfallig", "vikariat", "sommarjobb", "visstid", "sarskild visstidsanstallning" },
            _ => new[] { Normalize(requestedType) }
        };

        return terms.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private static void AddTerms(List<string> terms, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            terms.Add(value.Trim());
        }
    }

    private static void AddTerms(List<string> terms, IEnumerable<string> values)
    {
        foreach (var value in values)
        {
            AddTerms(terms, value);
        }
    }

    private static bool Contains(string source, string value) =>
        source.Contains(Normalize(value), StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return value.Trim()
            .ToLowerInvariant()
            .Replace("å", "a", StringComparison.Ordinal)
            .Replace("ä", "a", StringComparison.Ordinal)
            .Replace("ö", "o", StringComparison.Ordinal);
    }

    private sealed class JobTechSearchResult
    {
        public int Total { get; init; }
        public List<JobSearchResult> Jobs { get; init; } = new();
    }

    private sealed class JobTechSearchResponse
    {
        [JsonPropertyName("total")]
        public JobTechTotal? Total { get; set; }

        [JsonPropertyName("hits")]
        public List<JobTechAd> Hits { get; set; } = new();
    }

    private sealed class JobTechTotal
    {
        [JsonPropertyName("value")]
        public int Value { get; set; }
    }

    private sealed class JobTechAd
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("headline")]
        public string? Headline { get; set; }

        [JsonPropertyName("webpage_url")]
        public string? WebpageUrl { get; set; }

        [JsonPropertyName("publication_date")]
        public DateTimeOffset? PublishedAt { get; set; }

        [JsonPropertyName("application_deadline")]
        public DateTimeOffset? ApplicationDeadline { get; set; }

        [JsonPropertyName("description")]
        public JobTechDescription? Description { get; set; }

        [JsonPropertyName("needs")]
        public string? Needs { get; set; }

        [JsonPropertyName("requirements")]
        public string? Requirements { get; set; }

        [JsonPropertyName("conditions")]
        public string? Conditions { get; set; }

        [JsonPropertyName("experience_required")]
        public JsonElement ExperienceRequired { get; set; }

        [JsonPropertyName("employer")]
        public JobTechEmployer? Employer { get; set; }

        [JsonPropertyName("workplace_address")]
        public JobTechAddress? WorkplaceAddress { get; set; }

        [JsonPropertyName("employment_type")]
        public JobTechTaxonomyItem? EmploymentType { get; set; }

        [JsonPropertyName("workinghourstype")]
        public JobTechTaxonomyItem? WorkingHoursType { get; set; }

        [JsonPropertyName("scopeofwork")]
        public JobTechScopeOfWork? ScopeOfWork { get; set; }

        [JsonPropertyName("remote")]
        public bool? Remote { get; set; }

        [JsonPropertyName("application_details")]
        public JobTechApplicationDetails? ApplicationDetails { get; set; }
    }

    private sealed class JobTechDescription
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }

        [JsonPropertyName("text_formatted")]
        public string? TextFormatted { get; set; }
    }

    private sealed class JobTechEmployer
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    private sealed class JobTechAddress
    {
        [JsonPropertyName("municipality")]
        public string? Municipality { get; set; }

        [JsonPropertyName("city")]
        public string? City { get; set; }

        [JsonPropertyName("region")]
        public string? Region { get; set; }
    }

    private sealed class JobTechTaxonomyItem
    {
        [JsonPropertyName("label")]
        public string? Label { get; set; }
    }

    private sealed class JobTechScopeOfWork
    {
        [JsonPropertyName("min")]
        public int? Min { get; set; }

        [JsonPropertyName("max")]
        public int? Max { get; set; }
    }

    private sealed class JobTechApplicationDetails
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }
    }
}

public sealed class JobSearchApiException : Exception
{
    public JobSearchApiException(HttpStatusCode statusCode, string responseBody)
        : base($"JobTech API returned {(int)statusCode} ({statusCode}).")
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }

    public HttpStatusCode StatusCode { get; }
    public string ResponseBody { get; }
}
