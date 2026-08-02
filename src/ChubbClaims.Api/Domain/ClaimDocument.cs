namespace ChubbClaims.Api.Domain;

/// <summary>
/// A piece of supporting evidence attached to a claim (photo, police report, etc).
/// We store metadata + a reference URL rather than raw file bytes in the DB —
/// actual file storage (S3/Azure Blob) is out of scope for this assessment,
/// but the shape reflects how it would plug in.
/// </summary>
public class ClaimDocument
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public Claim? Claim { get; set; }

    public string FileName { get; set; } = string.Empty;
    public string StorageUrl { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
