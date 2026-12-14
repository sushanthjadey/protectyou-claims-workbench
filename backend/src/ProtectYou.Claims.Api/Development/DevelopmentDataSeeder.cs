using Microsoft.EntityFrameworkCore;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.ValueObjects;
using ProtectYou.Claims.Infrastructure.Persistence;

namespace ProtectYou.Claims.Api.Development;

/// <summary>
/// Inserts fictional local-development data for the claims workbench.
/// This seeder is intentionally not used in non-Development environments.
/// </summary>
public static class DevelopmentDataSeeder
{
    private const string AdjusterIdValue = "demo-adjuster";
    private const string ClaimReferencePrefix = "PY-DEMO-";
    private const string DemoCurrency = "USD";

/// <summary>
/// Seeds fictional demonstration claims for the Development environment.
/// </summary>
/// <param name="db">The claims database context.</param>
/// <param name="cancellationToken">The cancellation token.</param>
public static async Task SeedAsync(
    ClaimsDbContext db,
    CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        var existingReferences = await db.Claims
            .AsNoTracking()
            .Select(claim => claim.Reference)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (existingReferences.Any(reference =>
            reference.Value.StartsWith(ClaimReferencePrefix, StringComparison.Ordinal)))
        {
            return;
        }

        await using var transaction = await db.Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        var now = DateTimeOffset.UtcNow;
        var statuses = BuildStatusPlan();

        for (var index = 1; index <= statuses.Length; index++)
        {
            var claimNumber = index.ToString("D3");
            var claimId = new ClaimId(StableGuid(1, index));
            var policyId = StableGuid(2, index);
            var claimantId = StableGuid(3, index);
            var snapshotId = StableGuid(4, index);

            var policy = new Policy(policyId, $"DEMO-POL-{claimNumber}");
            var claimant = new Claimant(claimantId, $"Demo Claimant {claimNumber}");

            var reportedAt = now.AddDays(-(index * 2));
            var claim = new Claim(
                claimId,
                new ClaimReference($"{ClaimReferencePrefix}{claimNumber}"),
                new ClaimType(GetDemoClaimType(index)),
                new MarketCode(GetDemoMarketCode(index)),
                $"Fictional development claim {claimNumber}. Sample loss details for UI testing.",
                reportedAt);

            db.Policies.Add(policy);
            db.Claimants.Add(claimant);

            claim.AssignAdjuster(new AdjusterId(AdjusterIdValue), claim.Version);
            claim.SetPolicy(policyId, claim.Version);
            claim.AddClaimant(claimantId, claim.Version);

            var currency = new CurrencyCode(DemoCurrency);
            var reserve = new Money(1200m + (index * 375m), currency);
            var paid = new Money(index * 125m, currency);
            var recovery = new Money(index * 25m, currency);

            claim.AddExposureSnapshot(
                new ExposureSnapshot(
                    snapshotId,
                    claimId,
                    new ExposureAmounts(reserve, paid, recovery),
                    now),
                claim.Version);

            ApplyStatusPlan(claim, statuses[index - 1], now, index);
            db.Claims.Add(claim);
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static ClaimStatus[][] BuildStatusPlan() =>
    [
        [], [], [], [], [],
        [ClaimStatus.UnderReview],
        [ClaimStatus.UnderReview],
        [ClaimStatus.UnderReview],
        [ClaimStatus.UnderReview],
        [ClaimStatus.UnderReview],
        [ClaimStatus.UnderReview],
        [ClaimStatus.UnderReview],
        [ClaimStatus.UnderReview, ClaimStatus.AwaitingInformation],
        [ClaimStatus.UnderReview, ClaimStatus.AwaitingInformation],
        [ClaimStatus.UnderReview, ClaimStatus.AwaitingInformation],
        [ClaimStatus.UnderReview, ClaimStatus.AwaitingInformation],
        [ClaimStatus.UnderReview, ClaimStatus.Approved],
        [ClaimStatus.UnderReview, ClaimStatus.Approved],
        [ClaimStatus.UnderReview, ClaimStatus.Approved],
        [ClaimStatus.UnderReview, ClaimStatus.Approved],
        [ClaimStatus.UnderReview, ClaimStatus.Approved],
        [ClaimStatus.UnderReview, ClaimStatus.Declined],
        [ClaimStatus.UnderReview, ClaimStatus.Declined],
        [ClaimStatus.UnderReview, ClaimStatus.Declined],
        [ClaimStatus.UnderReview, ClaimStatus.Approved, ClaimStatus.Settled],
        [ClaimStatus.UnderReview, ClaimStatus.Approved, ClaimStatus.Settled],
        [ClaimStatus.UnderReview, ClaimStatus.Approved, ClaimStatus.Settled],
        [ClaimStatus.UnderReview, ClaimStatus.Approved, ClaimStatus.Settled],
        [ClaimStatus.UnderReview, ClaimStatus.Approved, ClaimStatus.Settled, ClaimStatus.Closed],
        [ClaimStatus.UnderReview, ClaimStatus.Approved, ClaimStatus.Settled, ClaimStatus.Closed]
    ];

    private static void ApplyStatusPlan(
        Claim claim,
        IReadOnlyList<ClaimStatus> transitions,
        DateTimeOffset seedTime,
        int claimNumber)
    {
        for (var step = 0; step < transitions.Count; step++)
        {
            var targetStatus = transitions[step];
            string? reason = targetStatus switch
            {
                ClaimStatus.AwaitingInformation =>
                    "Sample request for supporting information.",
                ClaimStatus.Declined =>
                    "Sample decline reason for development testing.",
                _ => null
            };

            claim.ChangeStatus(
                targetStatus,
                claim.Version,
                AdjusterIdValue,
                seedTime.AddMinutes(claimNumber * 10 + step),
                $"demo-seed-{claimNumber:D3}-{step + 1}",
                reason);
        }
    }

    private static string GetDemoClaimType(int index) =>
        (index % 3) switch
        {
            0 => "Demo-Motor",
            1 => "Demo-Property",
            _ => "Demo-Liability"
        };

    private static string GetDemoMarketCode(int index) =>
        $"DM{((index - 1) % 3) + 1:D2}";

    private static Guid StableGuid(int group, int index) =>
        Guid.Parse($"00000000-0000-000{group}-0000-{index:D12}");
}
