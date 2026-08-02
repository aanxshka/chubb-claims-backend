using ChubbClaims.Api.Domain;
using ChubbClaims.Api.Dtos;
using ChubbClaims.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChubbClaims.Api.Controllers;

/// <summary>
/// Deliberately thin: every method parses input, calls IClaimsService, and
/// maps the result/exception to an HTTP response. No business rules live here -
/// that's all in ClaimsService + ClaimStateMachine, so it stays testable
/// independent of HTTP.
/// </summary>
[ApiController]
[Route("api/claims")]
public class ClaimsController : ControllerBase
{
    private readonly IClaimsService _claimsService;

    public ClaimsController(IClaimsService claimsService)
    {
        _claimsService = claimsService;
    }

    /// <summary>Claimant files a new claim.</summary>
    [HttpPost]
    public async Task<ActionResult<ClaimResponse>> SubmitClaim(SubmitClaimRequest request)
    {
        var claim = await _claimsService.SubmitClaimAsync(
            request.ClaimantId, request.Type, request.IncidentDescription, request.IncidentDate, request.EstimatedAmount);

        return CreatedAtAction(nameof(GetClaim), new { claimId = claim.Id }, ClaimResponse.FromDomain(claim));
    }

    /// <summary>Full detail for a single claim, including its audit trail - used by both claimant tracking and staff review views.</summary>
    [HttpGet("{claimId:guid}")]
    public async Task<ActionResult<ClaimResponse>> GetClaim(Guid claimId)
    {
        var claim = await _claimsService.GetClaimAsync(claimId);
        if (claim is null) return NotFound();
        return ClaimResponse.FromDomain(claim, includeEvents: true);
    }

    /// <summary>
    /// The staff queue view. status=Submitted&amp;officerId=null -> unassigned incoming claims.
    /// status=UnderReview&amp;officerId={me} -> my active workload.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<ClaimResponse>>> ListClaims([FromQuery] ClaimStatus? status, [FromQuery] Guid? officerId)
    {
        var claims = await _claimsService.ListClaimsAsync(status, officerId);
        return claims.Select(c => ClaimResponse.FromDomain(c)).ToList();
    }

    [HttpPost("{claimId:guid}/pickup")]
    public Task<ActionResult<ClaimResponse>> PickUp(Guid claimId, PickUpClaimRequest request) =>
        Handle(() => _claimsService.PickUpClaimAsync(claimId, request.OfficerId));

    [HttpPost("{claimId:guid}/request-info")]
    public Task<ActionResult<ClaimResponse>> RequestInfo(Guid claimId, RequestAdditionalInfoRequest request) =>
        Handle(() => _claimsService.RequestAdditionalInfoAsync(claimId, request.OfficerId, request.Note));

    /// <summary>Claimant-facing: responding to an information request.</summary>
    [HttpPost("{claimId:guid}/submit-info")]
    public Task<ActionResult<ClaimResponse>> SubmitInfo(Guid claimId, SubmitAdditionalInfoRequest request) =>
        Handle(() => _claimsService.SubmitAdditionalInfoAsync(claimId, request.Note));

    [HttpPost("{claimId:guid}/approve")]
    public Task<ActionResult<ClaimResponse>> Approve(Guid claimId, ApproveClaimRequest request) =>
        Handle(() => _claimsService.ApproveClaimAsync(claimId, request.OfficerId));

    [HttpPost("{claimId:guid}/reject")]
    public Task<ActionResult<ClaimResponse>> Reject(Guid claimId, RejectClaimRequest request) =>
        Handle(() => _claimsService.RejectClaimAsync(claimId, request.OfficerId, request.Reason));

    [HttpPost("{claimId:guid}/settle")]
    public Task<ActionResult<ClaimResponse>> Settle(Guid claimId, SettleClaimRequest request) =>
        Handle(() => _claimsService.SettleClaimAsync(claimId, request.OfficerId));

    /// <summary>Manager-facing: total outstanding liability across all live claims.</summary>
    [HttpGet("exposure")]
    public async Task<ActionResult<LiabilityExposureResponse>> GetExposure()
    {
        var result = await _claimsService.GetLiabilityExposureAsync();
        return new LiabilityExposureResponse(result.TotalExposure, result.ExposureByType, result.OpenClaimCount);
    }

    /// <summary>
    /// Every claim mutation goes through the same shape: run the service call,
    /// translate InvalidClaimTransition -> 409, KeyNotFound -> 404. Centralising
    /// this here means every action endpoint above is a one-liner.
    /// </summary>
    private async Task<ActionResult<ClaimResponse>> Handle(Func<Task<Claim>> action)
    {
        try
        {
            var claim = await action();
            return ClaimResponse.FromDomain(claim);
        }
        catch (InvalidClaimTransitionException ex)
        {
            return Conflict(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
