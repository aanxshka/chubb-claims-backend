using ChubbClaims.Api.Data;
using ChubbClaims.Api.Domain;
using ChubbClaims.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChubbClaims.Api.Controllers;

[ApiController]
[Route("api/officers")]
public class OfficersController : ControllerBase
{
    private readonly IClaimsService _claimsService;
    private readonly ClaimsDbContext _db;

    public OfficersController(IClaimsService claimsService, ClaimsDbContext db)
    {
        _claimsService = claimsService;
        _db = db;
    }

    /// <summary>Lists all officers - convenience endpoint for finding IDs to test with.</summary>
    [HttpGet]
    public async Task<ActionResult<List<object>>> ListOfficers()
    {
        var officers = await _db.ClaimsOfficers
            .Select(o => new { o.Id, o.FullName, o.Email })
            .ToListAsync();

        return Ok(officers);
    }

    [HttpGet("{officerId:guid}/workload")]
    public async Task<ActionResult<Dictionary<ClaimStatus, int>>> GetWorkload(Guid officerId)
    {
        return await _claimsService.GetOfficerWorkloadAsync(officerId);
    }
}