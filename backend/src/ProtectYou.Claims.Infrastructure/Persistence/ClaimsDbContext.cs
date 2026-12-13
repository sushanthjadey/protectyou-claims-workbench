using Microsoft.EntityFrameworkCore;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Infrastructure.Persistence;

/// <summary>EF Core unit of work for the claims module.</summary>
public sealed class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    /// <summary>Claims and their aggregate-owned records.</summary>
    public DbSet<Claim> Claims => Set<Claim>();

    /// <summary>Claimant reference records.</summary>
    public DbSet<Claimant> Claimants => Set<Claimant>();

    /// <summary>Policy reference records.</summary>
    public DbSet<Policy> Policies => Set<Policy>();

    /// <summary>Repairer reference records.</summary>
    public DbSet<Repairer> Repairers => Set<Repairer>();

    /// <summary>Explicit relational links between claims and claimants.</summary>
    public DbSet<ClaimantClaim> ClaimantClaims => Set<ClaimantClaim>();

    /// <summary>Status history entries.</summary>
    public DbSet<ClaimEvent> ClaimEvents => Set<ClaimEvent>();

    /// <summary>Document metadata records; file bytes remain in private storage.</summary>
    public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();

    /// <summary>Recorded claim communications.</summary>
    public DbSet<ClaimCommunication> ClaimCommunications => Set<ClaimCommunication>();

    /// <summary>Time-stamped financial exposure snapshots.</summary>
    public DbSet<ExposureSnapshot> ExposureSnapshots => Set<ExposureSnapshot>();

    /// <summary>Loads a claim aggregate and restores its claimant identifiers.</summary>
    public async Task<Claim?> LoadClaimAsync(
        ClaimId claimId,
        CancellationToken cancellationToken = default
    )
    {
        var claim = await Claims
            .Include(item => item.Events)
            .Include(item => item.Documents)
            .Include(item => item.Communications)
            .Include(item => item.ExposureSnapshots)
            .AsSplitQuery()
            .SingleOrDefaultAsync(item => item.Id == claimId, cancellationToken)
            .ConfigureAwait(false);

        if (claim is null)
        {
            return null;
        }

        var persistedVersion = claim.Version;
        var claimantIds = await ClaimantClaims
            .Where(link => link.ClaimId == claimId)
            .Select(link => link.ClaimantId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var claimantId in claimantIds)
        {
            claim.AddClaimant(claimantId, claim.Version);
        }

        var versionEntry = Entry(claim).Property(item => item.Version);
        versionEntry.CurrentValue = persistedVersion;
        versionEntry.OriginalValue = persistedVersion;

        return claim;
    }

    /// <inheritdoc />
    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        var changedClaims = ChangeTracker
            .Entries<Claim>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified)
            .Select(entry => entry.Entity)
            .ToArray();

        foreach (var claim in changedClaims)
        {
            var persistedClaimantIds = await ClaimantClaims
                .Where(link => link.ClaimId == claim.Id)
                .Select(link => link.ClaimantId)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var claimantId in claim.ClaimantIds.Except(persistedClaimantIds))
            {
                ClaimantClaims.Add(
                    new ClaimantClaim { ClaimId = claim.Id, ClaimantId = claimantId }
                );
            }
        }

        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("claims");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClaimsDbContext).Assembly);
    }
}

/// <summary>Join row preserving the model's unresolved claimant cardinality.</summary>
public sealed class ClaimantClaim
{
    /// <summary>The claim identity.</summary>
    public ClaimId ClaimId { get; set; }

    /// <summary>The claimant identity.</summary>
    public Guid ClaimantId { get; set; }
}
