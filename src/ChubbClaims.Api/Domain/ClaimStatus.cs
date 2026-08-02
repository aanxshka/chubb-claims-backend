namespace ChubbClaims.Api.Domain;

/// <summary>
/// Every state a Claim can be in. This is the single source of truth for the
/// claims lifecycle — the ClaimStateMachine (see ClaimStateMachine.cs) uses this
/// enum to decide which transitions are legal.
/// </summary>
public enum ClaimStatus
{
    /// <summary>Claimant has filed the claim. Nobody has actioned it yet.</summary>
    Submitted = 0,

    /// <summary>A claims officer has picked it up and is actively assessing it.</summary>
    UnderReview = 1,

    /// <summary>Officer needs more information before they can decide. Waiting on the claimant.</summary>
    AdditionalInfoRequested = 2,

    /// <summary>Officer has approved the claim for payout.</summary>
    Approved = 3,

    /// <summary>Officer has rejected the claim. Terminal state — no further action.</summary>
    Rejected = 4,

    /// <summary>Payout has been processed. Terminal state.</summary>
    Settled = 5
}
