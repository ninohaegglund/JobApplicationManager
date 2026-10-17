using System.Security.Claims;
using JobApplicationManager.API.Features.SavedJobs.DTOs;
using JobApplicationManager.API.Features.SavedJobs.Interfaces;
using JobApplicationManager.API.Features.Jobs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobApplicationManager.API.Features.SavedJobs;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SavedJobsController : ControllerBase
{
    private readonly ISavedJobService _savedJobService;

    public SavedJobsController(ISavedJobService savedJobService)
    {
        _savedJobService = savedJobService;
    }

    [HttpPost]
    public async Task<ActionResult<SavedJobResponse>> Create(
        [FromBody] CreateSavedJobRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var savedJob = await _savedJobService.CreateAsync(
                GetUserId(),
                request.ExternalJobId,
                request.Snapshot,
                cancellationToken);

            if (savedJob is null)
            {
                return NotFound("Annonsen kunde inte hämtas. Den kan ha tagits bort från JobTech.");
            }

            return Ok(savedJob);
        }
        catch (JobSearchApiException exception)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                message = "Kunde inte hämta annonsen från Arbetsförmedlingen.",
                statusCode = (int)exception.StatusCode
            });
        }
    }

    [HttpGet]
    public async Task<ActionResult<List<SavedJobResponse>>> GetAll()
    {
        return Ok(await _savedJobService.GetAllForUserAsync(GetUserId()));
    }

    [HttpPost("{id:int}/apply")]
    public async Task<IActionResult> AddToApplications(int id)
    {
        var application = await _savedJobService.AddToApplicationsAsync(GetUserId(), id);

        if (application is null)
        {
            return NotFound();
        }

        return Ok(application);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _savedJobService.DeleteAsync(GetUserId(), id);
        return deleted ? NoContent() : NotFound();
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
                          User.FindFirst("sub")?.Value;

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid or missing user ID claim.");
        }

        return userId;
    }
}
