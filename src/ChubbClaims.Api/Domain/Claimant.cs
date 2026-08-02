namespace ChubbClaims.Api.Domain;

/// <summary>
/// A person who files claims. Deliberately minimal — this assessment is about
/// the claims backend, not a full identity/policy management system, so we
/// keep just enough to link a claim to a real person and their policy.
/// </summary>
public class Claimant
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PolicyNumber { get; set; } = string.Empty;

    public ICollection<Claim> Claims { get; set; } = new List<Claim>();
}
