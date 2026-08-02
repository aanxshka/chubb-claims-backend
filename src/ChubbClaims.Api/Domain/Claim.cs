namespace ChubbClaims.Api.Domain;

/// <summary>
/// The central entity in the system. A Claim moves through ClaimStatus states
/// over its lifetime; every transition is recorded as a ClaimEvent for audit
/// purposes (see ClaimEvent.cs).
///
/// EstimatedAmount is what powers "liability exposure" reporting: the sum of
/// EstimatedAmount across all claims that are not yet in a terminal state
/// (Rejected/Settled) represents money Chubb is currently on the hook for.
/// </summary>
public class Claim
{
    public Guid Id { get; set; }

    public Guid ClaimantId { get; set; }
    public Claimant? Claimant { get; set; }

    /// <summary>Null until a claims officer picks the claim up.</summary>
    public Guid? AssignedOfficerId { get; set; }
    public ClaimsOfficer? AssignedOfficer { get; set; }

    public ClaimType Type { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Submitted;

    public string IncidentDescription { get; set; } = string.Empty;
    public DateTime IncidentDate { get; set; }

    /// <summary>
    /// The claimed / estimated payout amount. Set at submission, may be revised
    /// by the officer during review. This is the figure liability exposure
    /// reporting sums over.
    /// </summary>
    public decimal EstimatedAmount { get; set; }

    /// <summary>Populated only if Status is AdditionalInfoRequested — what the officer needs from the claimant.</summary>
    public string? InfoRequestNote { get; set; }

    /// <summary>Populated only if Status is Rejected — required so the claimant understands why.</summary>
    public string? RejectionReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ClaimDocument> Documents { get; set; } = new List<ClaimDocument>();
    public ICollection<ClaimEvent> Events { get; set; } = new List<ClaimEvent>();
}
