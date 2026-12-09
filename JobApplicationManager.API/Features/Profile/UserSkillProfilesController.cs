using System.Security.Claims;
using JobApplicationManager.API.Features.Profile.DTOs;
using JobApplicationManager.API.Features.Profile.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobApplicationManager.API.Features.Profile;

[ApiController]
[Route("api/profile/skills")]
[Authorize]
public class UserSkillProfilesController : ControllerBase
{
    private readonly IUserSkillProfileService _service;
    public UserSkillProfilesController(IUserSkillProfileService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<UserSkillProfileDto>> Get() => Ok(await _service.GetAsync(GetUserId()));

    [HttpPut]
    public async Task<ActionResult<UserSkillProfileDto>> Put([FromBody] UserSkillProfileDto profile) =>
        Ok(await _service.SaveAsync(GetUserId(), profile));

    [HttpPost("import-pdf")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<ActionResult<UserSkillProfileDto>> ImportPdf([FromForm] ImportPdfRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _service.ImportPdfAsync(GetUserId(), request, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (UglyToad.PdfPig.Core.PdfDocumentFormatException) { return BadRequest(new { message = "The uploaded file is not a readable PDF." }); }
    }

    [HttpPost("/api/applications/{id:int}/analyze")]
    public async Task<ActionResult<JobAnalysisDto>> AnalyzeApplication(int id, CancellationToken cancellationToken)
    {
        if ((await _service.GetAsync(GetUserId())).UpdatedAt is null)
            return BadRequest(new { message = "Save a skills profile before analyzing a job." });
        try
        {
            var result = await _service.AnalyzeApplicationAsync(GetUserId(), id, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost("/api/jobs/analyze")]
    public async Task<ActionResult<JobAnalysisDto>> AnalyzeJob([FromBody] AnalyzeJobRequest request, CancellationToken cancellationToken)
    {
        if ((await _service.GetAsync(GetUserId())).UpdatedAt is null)
            return BadRequest(new { message = "Save a skills profile before analyzing a job." });
        if (string.IsNullOrWhiteSpace(request.JobText)) return BadRequest(new { message = "Job text is required." });
        return Ok(await _service.AnalyzeJobAsync(GetUserId(), request.JobText, cancellationToken));
    }

    private Guid GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(claim, out var userId)) throw new UnauthorizedAccessException("Invalid or missing user ID claim.");
        return userId;
    }
}

public class AnalyzeJobRequest { public string JobText { get; set; } = string.Empty; }
