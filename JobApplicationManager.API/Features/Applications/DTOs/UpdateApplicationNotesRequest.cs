using System.ComponentModel.DataAnnotations;

namespace JobApplicationManager.API.Features.Applications.DTOs;

public class UpdateApplicationNotesRequest
{
    [MaxLength(2000)]
    public string? Notes { get; set; }
}
