using ChubbClaims.Api.Data;
using ChubbClaims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ChubbClaims.Api.Services;

/// <summary>
/// Thrown when a caller attempts a transition that ClaimStateMachine forbids.
/// Mapped to HTTP 409 Conflict in the controller layer.
/// </summary>
public class InvalidClaimTransitionException : Exception
{
    public InvalidClaimTransitionException(ClaimStatus from, ClaimStatus to)
        : base($"Cannot transition claim from '{from}' to '{to}'.") { }
}

public class ClaimsService : IClaimsService
{
    private readonly ClaimsDbContext _db;

    public ClaimsService(ClaimsDbContext db)
    {
        _db = db;
    }

    public async Task<Claim> SubmitClaimAsync(Guid claimantId, ClaimType type, string description, DateTime incidentDate, decimal estimatedAmount)
    {
        var claimant = await _db.Claimants.FindAsync(claimantId)
            ?? throw new KeyNotFoundException($"Claimant '{claimantId}' not found.");

        var claim = new Claim
        {
            Id = Guid.NewGuid(),
            ClaimantId = claimant.Id,
            Type = type,
            IncidentDescription = description,
            IncidentDate = incidentDate,
            EstimatedAmount = estimatedAmount,
            Status = ClaimStatus.Submitted
        };

        _db.Claims.Add(claim);

        // The very first event has no "from" state to speak of; we record
        // Submitted -> Submitted to keep a consistent, queryable creation record.
        RecordEvent(claim, ClaimStatus.Submitted, ClaimStatus.Submitted, $"Claimant:{claimantId}", "Claim submitted.");

        await _db.SaveChangesAsync();
        return claim;
    }

    public async Task<Claim?> GetClaimAsync(Guid claimId)
    {
        return await _db.Claims
            .Include(c => c.Claimant)
            .Include(c => c.AssignedOfficer)
            .Include(c => c.Documents)
            .Include(c => c.Events.OrderBy(e => e.OccurredAt))
            .FirstOrDefaultAsync(c => c.Id == claimId);
    }

    public async Task<List<Claim>> ListClaimsAsync(ClaimStatus? status, Guid? assignedOfficerId)
    {
        var query = _db.Claims.Include(c => c.Claimant).AsQueryable();

        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);

        if (assignedOfficerId.HasValue)
            query = query.Where(c => c.AssignedOfficerId == assignedOfficerId.Value);

        return await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
    }

    public async Task<Claim> PickUpClaimAsync(Guid claimId, Guid officerId)
    {
        var claim = await RequireClaim(claimId);
        var officer = await _db.ClaimsOfficers.FindAsync(officerId)
            ?? throw new KeyNotFoundException($"Officer '{officerId}' not found.");

        Transition(claim, ClaimStatus.UnderReview, $"Officer:{officerId}", "Claim picked up for review.");
        claim.AssignedOfficerId = officer.Id;

        await _db.SaveChangesAsync();
        return claim;
    }

    public async Task<Claim> RequestAdditionalInfoAsync(Guid claimId, Guid officerId, string note)
    {
        var claim = await RequireClaim(claimId);
        Transition(claim, ClaimStatus.AdditionalInfoRequested, $"Officer:{officerId}", note);
        claim.InfoRequestNote = note;

        await _db.SaveChangesAsync();
        return claim;
    }

    public async Task<Claim> SubmitAdditionalInfoAsync(Guid claimId, string note)
    {
        var claim = await RequireClaim(claimId);
        Transition(claim, ClaimStatus.UnderReview, $"Claimant:{claim.ClaimantId}", note);
        claim.InfoRequestNote = null;

        await _db.SaveChangesAsync();
        return claim;
    }

    public async Task<Claim> ApproveClaimAsync(Guid claimId, Guid officerId)
    {
        var claim = await RequireClaim(claimId);
        Transition(claim, ClaimStatus.Approved, $"Officer:{officerId}", "Claim approved.");

        await _db.SaveChangesAsync();
        return claim;
    }

    public async Task<Claim> RejectClaimAsync(Guid claimId, Guid officerId, string reason)
    {
        var claim = await RequireClaim(claimId);
        Transition(claim, ClaimStatus.Rejected, $"Officer:{officerId}", reason);
        claim.RejectionReason = reason;

        await _db.SaveChangesAsync();
        return claim;
    }

    public async Task<Claim> SettleClaimAsync(Guid claimId, Guid officerId)
    {
        var claim = await RequireClaim(claimId);
        Transition(claim, ClaimStatus.Settled, $"Officer:{officerId}", "Payout processed.");

        await _db.SaveChangesAsync();
        return claim;
    }

    public async Task<LiabilityExposureResult> GetLiabilityExposureAsync()
    {
        var openClaims = await _db.Claims
            .Where(c => c.Status == ClaimStatus.Submitted
                     || c.Status == ClaimStatus.UnderReview
                     || c.Status == ClaimStatus.AdditionalInfoRequested
                     || c.Status == ClaimStatus.Approved)
            .ToListAsync();

        var byType = openClaims
            .GroupBy(c => c.Type)
            .ToDictionary(g => g.Key, g => g.Sum(c => c.EstimatedAmount));

        // total exposure + exposure by status category 
        return new LiabilityExposureResult(
            TotalExposure: openClaims.Sum(c => c.EstimatedAmount),
            ExposureByType: byType,
            OpenClaimCount: openClaims.Count);
    }

    // how many officers in each stage 
    public async Task<Dictionary<ClaimStatus, int>> GetOfficerWorkloadAsync(Guid officerId)
    {
        return await _db.Claims
            .Where(c => c.AssignedOfficerId == officerId)
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count);
    }

    // ---- internal helpers ----

    private async Task<Claim> RequireClaim(Guid claimId)
    {
        return await _db.Claims.FirstOrDefaultAsync(c => c.Id == claimId)
            ?? throw new KeyNotFoundException($"Claim '{claimId}' not found.");
    }

    /// <summary>
    /// Applies a status change IF AND ONLY IF the state machine allows it, and
    /// records the audit event. This is the single choke point every status
    /// change in the service passes through - no controller or service method
    /// mutates claim.Status directly.
    /// </summary>
    private void Transition(Claim claim, ClaimStatus to, string triggeredBy, string? note)
    {
        if (!ClaimStateMachine.CanTransition(claim.Status, to))
            throw new InvalidClaimTransitionException(claim.Status, to);

        RecordEvent(claim, claim.Status, to, triggeredBy, note);
        claim.Status = to;
        claim.UpdatedAt = DateTime.UtcNow;
    }

    private void RecordEvent(Claim claim, ClaimStatus from, ClaimStatus to, string triggeredBy, string? note)
    {
        var claimEvent = new ClaimEvent
        {
            Id = Guid.NewGuid(),
            ClaimId = claim.Id,
            FromStatus = from,
            ToStatus = to,
            TriggeredBy = triggeredBy,
            Note = note,
            OccurredAt = DateTime.UtcNow
        };

        // Track this explicitly via the DbSet rather than only appending to
        // claim.Events. EF only discovers nav-collection additions when it
        // walks the graph during SaveChanges, and because Id is already set
        // to a real Guid at that point, EF's cascade-add heuristic assumes
        // the row already exists and issues an UPDATE instead of an INSERT
        // (0 rows affected -> DbUpdateConcurrencyException). Adding it to the
        // DbSet directly marks it Added unambiguously.
        _db.ClaimEvents.Add(claimEvent);
        claim.Events.Add(claimEvent);
    }
}
