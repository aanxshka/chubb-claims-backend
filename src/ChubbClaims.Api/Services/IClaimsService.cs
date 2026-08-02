using ChubbClaims.Api.Domain;

namespace ChubbClaims.Api.Services;

public interface IClaimsService
{
    Task<Claim> SubmitClaimAsync(Guid claimantId, ClaimType type, string description, DateTime incidentDate, decimal estimatedAmount);

    Task<Claim?> GetClaimAsync(Guid claimId);

    /// <summary>Staff queue view: optionally filter by status and/or the officer it's assigned to.</summary>
    Task<List<Claim>> ListClaimsAsync(ClaimStatus? status, Guid? assignedOfficerId);

    /// <summary>An officer picks an unassigned claim off the queue: Submitted -> UnderReview.</summary>
    Task<Claim> PickUpClaimAsync(Guid claimId, Guid officerId);

    /// <summary>UnderReview -> AdditionalInfoRequested.</summary>
    Task<Claim> RequestAdditionalInfoAsync(Guid claimId, Guid officerId, string note);

    /// <summary>Claimant responds: AdditionalInfoRequested -> UnderReview.</summary>
    Task<Claim> SubmitAdditionalInfoAsync(Guid claimId, string note);

    /// <summary>UnderReview -> Approved.</summary>
    Task<Claim> ApproveClaimAsync(Guid claimId, Guid officerId);

    /// <summary>UnderReview -> Rejected.</summary>
    Task<Claim> RejectClaimAsync(Guid claimId, Guid officerId, string reason);

    /// <summary>Approved -> Settled (payout processed).</summary>
    Task<Claim> SettleClaimAsync(Guid claimId, Guid officerId);

    /// <summary>Total money currently "at risk" across all non-terminal claims, optionally split by type.</summary>
    Task<LiabilityExposureResult> GetLiabilityExposureAsync();

    /// <summary>Claim counts by status for a given officer - powers their workload dashboard.</summary>
    Task<Dictionary<ClaimStatus, int>> GetOfficerWorkloadAsync(Guid officerId);
}

public record LiabilityExposureResult(
    decimal TotalExposure,
    Dictionary<ClaimType, decimal> ExposureByType,
    int OpenClaimCount);
