namespace ChubbClaims.Api.Domain;

/// <summary>
/// Encodes every legal transition between ClaimStatus values in one place.
/// This is the single source of truth for the claims lifecycle business rule:
/// "a claim may only move to certain next states from its current state."
///
/// Deliberately implemented as a static lookup table rather than scattered
/// if/else checks across controllers/services, so the entire lifecycle can be
/// read (and defended) at a glance.
/// </summary>
public static class ClaimStateMachine
{
    private static readonly Dictionary<ClaimStatus, ClaimStatus[]> AllowedTransitions = new()
    {
        [ClaimStatus.Submitted] = new[] { ClaimStatus.UnderReview },

        [ClaimStatus.UnderReview] = new[]
        {
            ClaimStatus.AdditionalInfoRequested,
            ClaimStatus.Approved,
            ClaimStatus.Rejected
        },

        [ClaimStatus.AdditionalInfoRequested] = new[]
        {
            // Claimant responds -> back into the review queue.
            ClaimStatus.UnderReview
        },

        [ClaimStatus.Approved] = new[]
        {
            ClaimStatus.Settled
        },

        // Terminal states: no outgoing transitions.
        [ClaimStatus.Rejected] = Array.Empty<ClaimStatus>(),
        [ClaimStatus.Settled] = Array.Empty<ClaimStatus>()
    };

    /// <summary>True if moving from `from` to `to` is a legal transition.</summary>
    public static bool CanTransition(ClaimStatus from, ClaimStatus to)
    {
        return AllowedTransitions.TryGetValue(from, out var allowed) && allowed.Contains(to);
    }

    /// <summary>Every status this claim could legally move to next, given its current status.</summary>
    public static IReadOnlyList<ClaimStatus> GetAllowedNextStates(ClaimStatus from)
    {
        return AllowedTransitions.TryGetValue(from, out var allowed) ? allowed : Array.Empty<ClaimStatus>();
    }

    /// <summary>
    /// A claim contributes to outstanding liability exposure while it's "live" —
    /// i.e. not yet in a terminal state. Rejected claims never pay out; Settled
    /// claims have already been paid, so the money is no longer "at risk", it's spent.
    /// </summary>
    public static bool ContributesToLiabilityExposure(ClaimStatus status)
    {
        return status is ClaimStatus.Submitted
            or ClaimStatus.UnderReview
            or ClaimStatus.AdditionalInfoRequested
            or ClaimStatus.Approved;
    }
}
