using ChubbClaims.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChubbClaims.Api.Controllers;

[ApiController]
[Route("api/claimants")]
public class ClaimantsController : ControllerBase
{
    private readonly ClaimsDbContext _db;

    public ClaimantsController(ClaimsDbContext db)
    {
        _db = db;
    }

    /// <summary>Lists all claimants - convenience endpoint for finding IDs to test with.</summary>
    [HttpGet]
    public async Task<ActionResult<List<object>>> ListClaimants()
    {
        var claimants = await _db.Claimants
            .Select(c => new { c.Id, c.FullName, c.Email, c.PolicyNumber })
            .ToListAsync();

        return Ok(claimants);
    }
}