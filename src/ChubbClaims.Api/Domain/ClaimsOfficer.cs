namespace ChubbClaims.Api.Domain;

/// <summary>
/// A Chubb staff member who reviews and progresses claims.
/// AssignedClaims powers the "my workload" queries staff need.
/// </summary>
public class ClaimsOfficer
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public ICollection<Claim> AssignedClaims { get; set; } = new List<Claim>();
}
