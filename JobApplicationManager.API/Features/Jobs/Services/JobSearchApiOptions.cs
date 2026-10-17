namespace JobApplicationManager.API.Features.Jobs.Services;

public class JobSearchApiOptions
{
    public string BaseUrl { get; set; } = "https://jobsearch.api.jobtechdev.se";
    public string? ApiKey { get; set; }
}
