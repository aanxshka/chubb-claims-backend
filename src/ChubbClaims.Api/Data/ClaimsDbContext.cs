using ChubbClaims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ChubbClaims.Api.Data;

/// <summary>
/// EF Core's representation of "the database". Each DbSet below becomes a table.
/// Using SQLite for this assessment (see Program.cs) — zero setup, file-based,
/// runs identically on any machine with no external DB server required. In a
/// real deployment this would be Postgres/SQL Server; only the connection
/// string and provider package would change, none of the entity code.
/// </summary>
public class ClaimsDbContext : DbContext
{
    public ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : base(options) { }

    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<Claimant> Claimants => Set<Claimant>();
    public DbSet<ClaimsOfficer> ClaimsOfficers => Set<ClaimsOfficer>();
    public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();
    public DbSet<ClaimEvent> ClaimEvents => Set<ClaimEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Store enums as their string name rather than the raw int.
        // Trades a little storage/index efficiency for something that stays
        // human-readable if anyone inspects the DB directly (SQL, DB browser) —
        // worth it at this scale, and avoids "what does status=3 mean?" bugs
        // if the enum ordering ever changes.
        modelBuilder.Entity<Claim>()
            .Property(c => c.Status)
            .HasConversion<string>(); // saves the actual string instead of the "hidden assigned number" 

        modelBuilder.Entity<Claim>()
            .Property(c => c.Type)
            .HasConversion<string>();

        modelBuilder.Entity<ClaimEvent>()
            .Property(e => e.FromStatus)
            .HasConversion<string>();

        modelBuilder.Entity<ClaimEvent>()
            .Property(e => e.ToStatus)
            .HasConversion<string>();

        // A claim's EstimatedAmount is money -> use a precise decimal column,
        // not a float, to avoid rounding errors on financial figures.
        modelBuilder.Entity<Claim>()
            .Property(c => c.EstimatedAmount)
            .HasColumnType("decimal(18,2)");

        // Index these two columns to build a "fast lookup" structure --> showing all claims of a 
        // certain status or assigned officer can be done efficeintly because datbase will jump straight 
        // to matching rows rather than scanning the whole database (even as data grows, query will be fast)
        modelBuilder.Entity<Claim>()
            .HasIndex(c => c.Status);

        modelBuilder.Entity<Claim>()
            .HasIndex(c => c.AssignedOfficerId);

        modelBuilder.Entity<Claim>()
            .HasOne(c => c.Claimant)
            .WithMany(cl => cl.Claims)
            .HasForeignKey(c => c.ClaimantId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Claim>()
            .HasOne(c => c.AssignedOfficer)
            .WithMany(o => o.AssignedClaims)
            .HasForeignKey(c => c.AssignedOfficerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
