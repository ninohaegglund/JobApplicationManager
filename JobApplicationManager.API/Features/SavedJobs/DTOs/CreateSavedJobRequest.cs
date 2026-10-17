using System.ComponentModel.DataAnnotations;
using JobApplicationManager.API.Features.Jobs.DTOs;

namespace JobApplicationManager.API.Features.SavedJobs.DTOs;

public class CreateSavedJobRequest
{
    [Required]
    [MaxLength(100)]
    public string ExternalJobId { get; set; } = string.Empty;

    // Optional fallback if the ad is removed between search and save.
    public JobSearchResult? Snapshot { get; set; }
}
