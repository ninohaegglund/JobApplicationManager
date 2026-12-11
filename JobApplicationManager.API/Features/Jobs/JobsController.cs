using JobApplicationManager.API.Features.Jobs.DTOs;
using JobApplicationManager.API.Features.Jobs.Interfaces;
using JobApplicationManager.API.Features.Jobs.Services;
using JobApplicationManager.API.Features.Profile.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobApplicationManager.API.Features.Jobs;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class JobsController : ControllerBase
{
    private readonly IJobSearchService _jobSearchService;
    private readonly IUserSkillProfileService _profileService;

    public JobsController(IJobSearchService jobSearchService, IUserSkillProfileService profileService)
    {
        _jobSearchService = jobSearchService;
        _profileService = profileService;
    }

    [HttpGet("search")]
    public async Task<ActionResult<JobSearchResponse>> Search(
        [FromQuery] JobSearchRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Limit is < 1 or > 100)
        {
            return BadRequest("Limit must be between 1 and 100.");
        }

        var hasSearchTerms = !string.IsNullOrWhiteSpace(request.Q) ||
                             request.Roles.Any(x => !string.IsNullOrWhiteSpace(x)) ||
                             request.Keywords.Any(x => !string.IsNullOrWhiteSpace(x)) ||
                             request.Locations.Any(x => !string.IsNullOrWhiteSpace(x));

        if (!hasSearchTerms)
        {
            return BadRequest("Provide at least one search term, role, keyword or location.");
        }

        try
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value;
            if (Guid.TryParse(userIdClaim, out var userId))
                request.UserHasSeniorExperience = SeniorityScoring.ProfileIndicatesSeniorExperience(await _profileService.GetAsync(userId));
            var result = await _jobSearchService.SearchAsync(request, cancellationToken);
            return Ok(result);
        }
        catch (JobSearchApiException exception)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                message = "Arbetsförmedlingens jobbsöknings-API kunde inte svara.",
                statusCode = (int)exception.StatusCode
            });
        }
    }
}
