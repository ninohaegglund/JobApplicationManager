using System.ComponentModel.DataAnnotations;

namespace JobApplicationManager.API.Features.Profile.DTOs;

public class ImportPdfRequest
{
    public IFormFile? File { get; set; }
    public Guid? FileId { get; set; }
}
