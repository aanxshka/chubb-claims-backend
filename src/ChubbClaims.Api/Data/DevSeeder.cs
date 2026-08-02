using ChubbClaims.Api.Domain;

namespace ChubbClaims.Api.Data;

/// <summary>
/// Seeds a handful of reference records (claimants, officers, a couple of
/// sample claims) so the API is demoable immediately after `dotnet run`,
/// with no manual Swagger clicking required just to get started. Only runs
/// if the Claimants table is empty, so it's safe on every startup.
/// </summary>
public static class DevSeeder
{
    public static void SeedIfEmpty(ClaimsDbContext db)
    {
        if (db.Claimants.Any()) return;

        var claimant1 = new Claimant { Id = Guid.NewGuid(), FullName = "Wei Ling Tan", Email = "weiling.tan@example.com", PolicyNumber = "SG-MTR-10234" };
        var claimant2 = new Claimant { Id = Guid.NewGuid(), FullName = "Marcus Lim", Email = "marcus.lim@example.com", PolicyNumber = "SG-PROP-88210" };

        var officer1 = new ClaimsOfficer { Id = Guid.NewGuid(), FullName = "Priya Nair", Email = "priya.nair@chubb.com" };

        db.Claimants.AddRange(claimant1, claimant2);
        db.ClaimsOfficers.Add(officer1);

        var sampleClaim = new Claim
        {
            Id = Guid.NewGuid(),
            ClaimantId = claimant1.Id,
            Type = ClaimType.Motor,
            Status = ClaimStatus.Submitted,
            IncidentDescription = "Rear-end collision at a traffic light on the ECP.",
            IncidentDate = DateTime.UtcNow.AddDays(-2),
            EstimatedAmount = 4800m,
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            UpdatedAt = DateTime.UtcNow.AddDays(-2)
        };
        sampleClaim.Events.Add(new ClaimEvent
        {
            Id = Guid.NewGuid(),
            ClaimId = sampleClaim.Id,
            FromStatus = ClaimStatus.Submitted,
            ToStatus = ClaimStatus.Submitted,
            TriggeredBy = $"Claimant:{claimant1.Id}",
            Note = "Claim submitted.",
            OccurredAt = sampleClaim.CreatedAt
        });

        db.Claims.Add(sampleClaim);
        db.SaveChanges();
    }
}
