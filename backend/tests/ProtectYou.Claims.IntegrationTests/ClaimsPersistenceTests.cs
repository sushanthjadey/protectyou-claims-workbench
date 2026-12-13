using Microsoft.EntityFrameworkCore;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.ValueObjects;
using ProtectYou.Claims.Infrastructure.Persistence;

namespace ProtectYou.Claims.IntegrationTests;

/// <summary>PostgreSQL integration checks for mappings, constraints and concurrency.</summary>
public sealed class ClaimsPersistenceTests
{
    /// <summary>Persists aggregate records with UTC timestamps and decimal amounts.</summary>
    [PostgreSqlFact]
    public async Task Aggregate_RoundTripsMetadataEventsUtcAndFinancialPrecision()
    {
        var options = CreateOptions();
        await using var db = new ClaimsDbContext(options);
        await db.Database.MigrateAsync();

        var claim = CreateClaim();
        var policy = new Policy(Guid.NewGuid(), "SYNTHETIC-POLICY-42");
        var repairer = new Repairer(Guid.NewGuid(), "Synthetic repairer");
        db.Policies.Add(policy);
        db.Repairers.Add(repairer);
        claim.SetPolicy(policy.Id, expectedVersion: 0);
        claim.AssignAdjuster(new AdjusterId("adjuster-42"), expectedVersion: 1);
        claim.ChangeStatus(
            ClaimStatus.UnderReview,
            expectedVersion: 2,
            actorId: "adjuster-42",
            occurredAt: DateTimeOffset.Parse("2026-12-13T10:30:00+00:00"),
            correlationId: "request-42"
        );
        var storageKey = $"opaque-storage-key-{Guid.NewGuid():N}";
        claim.AddDocument(
            new ClaimDocument(
                Guid.NewGuid(),
                claim.Id,
                storageKey,
                "assessment.pdf",
                "application/pdf",
                2048,
                DateTimeOffset.Parse("2026-12-13T10:45:00+00:00"),
                "adjuster-42",
                "Assessment document"
            ),
            expectedVersion: 3
        );
        claim.AddExposureSnapshot(
            new ExposureSnapshot(
                Guid.NewGuid(),
                claim.Id,
                new ExposureAmounts(
                    new Money(123456789012345.12345678m, new CurrencyCode("GBP")),
                    new Money(21.12345678m, new CurrencyCode("GBP")),
                    new Money(0.00000001m, new CurrencyCode("GBP"))
                ),
                DateTimeOffset.Parse("2026-12-13T11:00:00+00:00")
            ),
            expectedVersion: 4
        );

        claim.AddCommunication(
            new ClaimCommunication(
                Guid.NewGuid(),
                claim.Id,
                CommunicationDirection.Outbound,
                "portal",
                DateTimeOffset.Parse("2026-12-13T11:15:00+00:00"),
                repairer.Id,
                "partner-42",
                "Repair review",
                "Repairer confirmed an inspection date.",
                DateTimeOffset.Parse("2026-12-13T11:20:00+00:00"),
                "adjuster-1"
            ),
            expectedVersion: 5
        );

        var claimant = new Claimant(Guid.NewGuid(), "Synthetic claimant");
        db.Claimants.Add(claimant);
        claim.AddClaimant(claimant.Id, expectedVersion: 6);

        await db.Claims.AddAsync(claim);
        await db.SaveChangesAsync();

        await using var readDb = new ClaimsDbContext(options);
        var persisted = await readDb.LoadClaimAsync(claim.Id);
        Assert.NotNull(persisted);

        Assert.Equal(claim.Reference.Value, persisted.Reference.Value);
        Assert.Equal(ClaimStatus.UnderReview, persisted.Status);
        Assert.Equal(7, persisted.Version);
        Assert.Contains(claimant.Id, persisted.ClaimantIds);
        Assert.Equal(policy.Id, persisted.PolicyId);
        Assert.Equal(TimeSpan.Zero, persisted.Events.Single().OccurredAt.Offset);
        Assert.Equal(storageKey, persisted.Documents.Single().StorageKey);
        Assert.Equal("adjuster-42", persisted.Documents.Single().UploadedBy);
        Assert.Equal("Assessment document", persisted.Documents.Single().Description);
        Assert.Equal(repairer.Id, persisted.Communications.Single().RepairerId);
        Assert.Equal(
            123456789012345.12345678m,
            persisted.ExposureSnapshots.Single().Amounts.Reserve.Amount
        );
        Assert.Equal("GBP", persisted.ExposureSnapshots.Single().Amounts.Recovery.Currency.Value);
    }

    /// <summary>Confirms one SaveChanges transaction rolls back a claim on FK failure.</summary>
    [PostgreSqlFact]
    public async Task SaveChanges_IsAtomicWhenClaimantForeignKeyFails()
    {
        var options = CreateOptions();
        await using var db = new ClaimsDbContext(options);
        await db.Database.MigrateAsync();

        var claim = CreateClaim();
        db.Claims.Add(claim);
        db.ClaimantClaims.Add(
            new ClaimantClaim { ClaimId = claim.Id, ClaimantId = Guid.NewGuid() }
        );

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        await using var verifyDb = new ClaimsDbContext(options);
        Assert.False(await verifyDb.Claims.AnyAsync(item => item.Id == claim.Id));
    }

    /// <summary>Confirms a stale tracked claim cannot overwrite a newer version.</summary>
    [PostgreSqlFact]
    public async Task VersionConcurrencyToken_RejectsAStaleAggregateUpdate()
    {
        var options = CreateOptions();
        var claim = CreateClaim();
        await using (var seedDb = new ClaimsDbContext(options))
        {
            await seedDb.Database.MigrateAsync();
            seedDb.Claims.Add(claim);
            await seedDb.SaveChangesAsync();
        }

        await using var firstDb = new ClaimsDbContext(options);
        await using var secondDb = new ClaimsDbContext(options);
        var first = await firstDb.Claims.SingleAsync(item => item.Id == claim.Id);
        var second = await secondDb.Claims.SingleAsync(item => item.Id == claim.Id);

        first.AssignAdjuster(new AdjusterId("adjuster-first"), expectedVersion: 0);
        second.AssignAdjuster(new AdjusterId("adjuster-second"), expectedVersion: 0);
        await firstDb.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondDb.SaveChangesAsync());
    }

    private static DbContextOptions<ClaimsDbContext> CreateOptions()
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "ConnectionStrings__ClaimsDatabase"
        );
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "PostgreSqlFact requires ConnectionStrings__ClaimsDatabase to point at a dedicated test database."
            );
        }

        return new DbContextOptionsBuilder<ClaimsDbContext>().UseNpgsql(connectionString).Options;
    }

    private static Claim CreateClaim() =>
        new(
            ClaimId.New(),
            new ClaimReference($"TEST-{Guid.NewGuid():N}"),
            new ClaimType("Motor"),
            new MarketCode("GB"),
            "Synthetic integration test claim",
            DateTimeOffset.Parse("2026-12-13T10:00:00+00:00")
        );
}

/// <summary>Runs a database integration test only when a test connection is configured.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class PostgreSqlFactAttribute : FactAttribute
{
    /// <summary>Marks the test skipped unless a PostgreSQL test connection is configured.</summary>
    public PostgreSqlFactAttribute()
    {
        if (
            string.IsNullOrWhiteSpace(
                Environment.GetEnvironmentVariable("ConnectionStrings__ClaimsDatabase")
            )
        )
        {
            Skip = "Set ConnectionStrings__ClaimsDatabase to a dedicated PostgreSQL test database.";
        }
    }
}
