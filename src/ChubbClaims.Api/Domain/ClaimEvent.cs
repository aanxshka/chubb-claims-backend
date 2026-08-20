namespace ChubbClaims.Api.Domain;

/// <summary>
/// An immutable audit record of a single state transition on a claim.
/// This is what gives us "how did this claim get here" traceability, and it's
/// also the natural place to hang Kafka publishing: whenever a ClaimEvent is
/// written, that's the signal we'd emit as an event (see AI_JOURNAL.md for the
/// reasoning on why this stays a DB write here rather than a full Kafka
/// producer within the assessment's time cap).
/// </summary>
public class ClaimEvent
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public Claim? Claim { get; set; }

    public ClaimStatus FromStatus { get; set; }
    public ClaimStatus ToStatus { get; set; }

    /// <summary>Who/what triggered this transition, e.g. "Officer:{id}" or "Claimant:{id}".</summary>
    public string TriggeredBy { get; set; } = string.Empty;

    public string? Note { get; set; }

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}

/* KAFKA 
Can add a Kafka producer call - publish a ClaimStatusChanged even to a topic right after writing the ClaimEvent
Downstream consumers (e.g. a notification service telling the claimant their claim moved) could subscribe to that topic 
and react independently without my API having to wait for them or know they exist 
*/