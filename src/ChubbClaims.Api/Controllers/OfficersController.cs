using ChubbClaims.Api.Domain;
using ChubbClaims.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChubbClaims.Api.Controllers;

[ApiController]
[Route("api/officers")]
public class OfficersController : ControllerBase
{
    private readonly IClaimsService _claimsService;

    public OfficersController(IClaimsService claimsService)
    {
        _claimsService = claimsService;
    }

    /// <summary>
    /// Claim counts grouped by status for this officer - "how much do I have
    /// in review vs waiting on the claimant vs ready to settle" at a glance.
    /// </summary>
    [HttpGet("{officerId:guid}/workload")]
    public async Task<ActionResult<Dictionary<ClaimStatus, int>>> GetWorkload(Guid officerId)
    {
        return await _claimsService.GetOfficerWorkloadAsync(officerId);
    }
}
