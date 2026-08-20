using ChubbClaims.Api.Domain;

namespace ChubbClaims.Api.Dtos;

// DTOs (Data Transfer Objects) intentionally mirror only what the API needs to
// expose or accept - never the raw Domain entities. This keeps the public API
// contract stable even if the internal model changes, and avoids accidentally
// leaking internal-only fields.

public record SubmitClaimRequest(Guid ClaimantId, ClaimType Type, string IncidentDescription, DateTime IncidentDate, decimal EstimatedAmount);

public record RequestAdditionalInfoRequest(Guid OfficerId, string Note);

public record SubmitAdditionalInfoRequest(string Note);

public record ApproveClaimRequest(Guid OfficerId);

public record RejectClaimRequest(Guid OfficerId, string Reason);

public record SettleClaimRequest(Guid OfficerId);

public record PickUpClaimRequest(Guid OfficerId);

public record ClaimEventResponse(ClaimStatus FromStatus, ClaimStatus ToStatus, string TriggeredBy, string? Note, DateTime OccurredAt);

public record ClaimResponse(
    Guid Id,
    Guid ClaimantId,
    string? ClaimantName,
    Guid? AssignedOfficerId,
    ClaimType Type,
    ClaimStatus Status,
    string IncidentDescription,
    DateTime IncidentDate,
    decimal EstimatedAmount,
    string? InfoRequestNote,
    string? RejectionReason,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<ClaimStatus> AllowedNextStates,
    List<ClaimEventResponse>? Events = null)
{
    public static ClaimResponse FromDomain(Claim c, bool includeEvents = false) => new(
        c.Id,
        c.ClaimantId,
        c.Claimant?.FullName,
        c.AssignedOfficerId,
        c.Type,
        c.Status,
        c.IncidentDescription,
        c.IncidentDate,
        c.EstimatedAmount,
        c.InfoRequestNote,
        c.RejectionReason,
        c.CreatedAt,
        c.UpdatedAt,
        ClaimStateMachine.GetAllowedNextStates(c.Status), // frontend does not need to know business rules, they can just render a button for each item in the list 
        includeEvents
            ? c.Events.Select(e => new ClaimEventResponse(e.FromStatus, e.ToStatus, e.TriggeredBy, e.Note, e.OccurredAt)).ToList()
            : null);
}

public record LiabilityExposureResponse(decimal TotalExposure, Dictionary<ClaimType, decimal> ExposureByType, int OpenClaimCount);
