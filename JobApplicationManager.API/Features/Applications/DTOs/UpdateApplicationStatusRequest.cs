using System.ComponentModel.DataAnnotations;
using JobApplicationManager.API.Data.Enums;

namespace JobApplicationManager.API.Features.Applications.DTOs;

public class UpdateApplicationStatusRequest
{
    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = string.Empty;
    [EnumDataType(typeof(ApplicationQuality))]
    public ApplicationQuality? ApplicationQuality { get; set; }
}
