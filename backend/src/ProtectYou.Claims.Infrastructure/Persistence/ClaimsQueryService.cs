using Microsoft.EntityFrameworkCore;
using ProtectYou.Claims.Application.Claims.Queries;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.ValueObjects;

namespace ProtectYou.Claims.Infrastructure.Persistence;

/// <summary>Efficient PostgreSQL-backed read projections for assigned claims.</summary>
internal sealed class ClaimsQueryService(ClaimsDbContext db) : IClaimsQueryService
{
    public async Task<PagedClaimsResponse> ListAsync(
        ClaimsQueryCriteria criteria,
        string adjusterId,
        CancellationToken cancellationToken = default
    )
    {
        var claims = ApplyFilters(db.Claims.AsNoTracking(), criteria, adjusterId);
        var totalCount = await claims.CountAsync(cancellationToken).ConfigureAwait(false);
        var offset = checked((criteria.Page - 1) * criteria.PageSize);

        var activities = GetActivityTimes();
        var pageRows = await ApplySort(claims, activities, criteria.Sort, criteria.Direction)
            .Skip(offset)
            .Take(criteria.PageSize)
            .Select(claim => new ClaimListProjection(
                claim.Id,
                claim.Reference,
                claim.Type,
                claim.Status,
                claim.Market,
                claim.ReportedAt,
                activities
                    .Where(activity => activity.ClaimId == claim.Id)
                    .Select(activity => (DateTimeOffset?)activity.OccurredAt)
                    .Max()
                    ?? claim.ReportedAt
            ))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var exposures = await GetLatestExposuresAsync(
                pageRows.Select(row => row.ClaimId).ToArray(),
                cancellationToken
            )
            .ConfigureAwait(false);

        var items = pageRows
            .Select(row => new ClaimListItemResponse(
                row.ClaimId.Value,
                row.Reference.Value,
                row.Type.Value,
                row.Status.ToString(),
                row.Market.Value,
                row.ReportedAt,
                row.LastActivityAt,
                exposures.GetValueOrDefault(row.ClaimId)
            ))
            .ToArray();

        return new PagedClaimsResponse(items, criteria.Page, criteria.PageSize, totalCount);
    }

    public async Task<ClaimDetailResponse?> GetAsync(
        Guid claimId,
        string adjusterId,
        CancellationToken cancellationToken = default
    )
    {
        var requestedId = new ClaimId(claimId);
        var claims = db
            .Claims.AsNoTracking()
            .Where(claim =>
                claim.Id == requestedId && claim.AssignedAdjuster == new AdjusterId(adjusterId)
            );
        var activities = GetActivityTimes();
        var row = await claims
            .Select(claim => new ClaimDetailProjection(
                claim.Id,
                claim.Reference,
                claim.Type,
                claim.Status,
                claim.Market,
                claim.ReportedAt,
                activities
                    .Where(activity => activity.ClaimId == claim.Id)
                    .Select(activity => (DateTimeOffset?)activity.OccurredAt)
                    .Max()
                    ?? claim.ReportedAt,
                claim.LossDetails,
                claim.Version,
                db.Policies.Where(policy => policy.Id == claim.PolicyId)
                    .Select(policy => policy.PolicyNumber)
                    .FirstOrDefault()
            ))
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (row is null)
        {
            return null;
        }

        var exposures = await GetLatestExposuresAsync([row.ClaimId], cancellationToken)
            .ConfigureAwait(false);

        return new ClaimDetailResponse(
            row.ClaimId.Value,
            row.Reference.Value,
            row.Type.Value,
            row.Status.ToString(),
            row.Market.Value,
            row.ReportedAt,
            row.LastActivityAt,
            exposures.GetValueOrDefault(row.ClaimId),
            row.Description,
            row.Version,
            row.PolicyReference
        );
    }

    private IQueryable<Claim> ApplyFilters(
        IQueryable<Claim> claims,
        ClaimsQueryCriteria criteria,
        string adjusterId
    )
    {
        var scoped = claims.Where(claim => claim.AssignedAdjuster == new AdjusterId(adjusterId));

        if (!string.IsNullOrWhiteSpace(criteria.Search))
        {
            var escaped = criteria
                .Search.Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
            var pattern = $"%{escaped}%";
            scoped = db
                .Claims.FromSqlInterpolated(
                    $"SELECT * FROM claims.claims WHERE claim_reference ILIKE {pattern} ESCAPE E'\\\\'"
                )
                .AsNoTracking()
                .Where(claim => claim.AssignedAdjuster == new AdjusterId(adjusterId));
        }

        if (criteria.Status is not null)
        {
            var status = Enum.Parse<ClaimStatus>(criteria.Status, ignoreCase: true);
            scoped = scoped.Where(claim => claim.Status == status);
        }

        if (criteria.ClaimType is not null)
        {
            var type = new ClaimType(criteria.ClaimType);
            scoped = scoped.Where(claim => claim.Type == type);
        }

        if (criteria.MarketCode is not null)
        {
            var market = new MarketCode(criteria.MarketCode);
            scoped = scoped.Where(claim => claim.Market == market);
        }

        return scoped;
    }

    private IQueryable<ActivityTime> GetActivityTimes()
    {
        var activities = db
            .ClaimEvents.AsNoTracking()
            .Select(item => new { item.ClaimId, item.OccurredAt })
            .Concat(
                db.ClaimCommunications.AsNoTracking()
                    .Select(item => new { item.ClaimId, item.OccurredAt })
            );

        return activities.Select(item => new ActivityTime
        {
            ClaimId = item.ClaimId,
            OccurredAt = item.OccurredAt,
        });
    }

    private async Task<Dictionary<ClaimId, ExposureSummaryResponse>> GetLatestExposuresAsync(
        ClaimId[] claimIds,
        CancellationToken cancellationToken
    )
    {
        if (claimIds.Length == 0)
        {
            return [];
        }

        var snapshots = db
            .ExposureSnapshots.AsNoTracking()
            .Where(item => claimIds.Contains(item.ClaimId));
        var latestByClaim = snapshots
            .GroupBy(item => item.ClaimId)
            .Select(group => new { ClaimId = group.Key, AsOf = group.Max(item => item.AsOf) });
        var rows = await (
            from snapshot in snapshots
            join latest in latestByClaim
                on new { snapshot.ClaimId, snapshot.AsOf } equals new
                {
                    latest.ClaimId,
                    latest.AsOf,
                }
            select new ExposureProjection(
                snapshot.Id,
                snapshot.ClaimId,
                snapshot.Amounts.Reserve.Currency,
                snapshot.Amounts.Reserve.Amount,
                snapshot.Amounts.Paid.Amount,
                snapshot.Amounts.Recovery.Amount,
                snapshot.AsOf
            )
        )
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows.GroupBy(row => row.ClaimId)
            .ToDictionary(
                group => group.Key,
                group =>
                {
                    var row = group.OrderByDescending(item => item.SnapshotId).First();
                    return new ExposureSummaryResponse(
                        row.Currency.Value,
                        row.ReserveAmount,
                        row.PaidAmount,
                        row.RecoveryAmount,
                        row.AsOf
                    );
                }
            );
    }

    private static IOrderedQueryable<Claim> ApplySort(
        IQueryable<Claim> query,
        IQueryable<ActivityTime> activities,
        string sort,
        string direction
    )
    {
        var ascending = direction.Equals("asc", StringComparison.OrdinalIgnoreCase);
        var ordered = (sort, ascending) switch
        {
            ("reportedAt", true) => query.OrderBy(claim => claim.ReportedAt),
            ("reportedAt", false) => query.OrderByDescending(claim => claim.ReportedAt),
            ("lastActivityAt", true) => query.OrderBy(claim =>
                activities
                    .Where(activity => activity.ClaimId == claim.Id)
                    .Select(activity => (DateTimeOffset?)activity.OccurredAt)
                    .Max()
                ?? claim.ReportedAt
            ),
            ("lastActivityAt", false) => query.OrderByDescending(claim =>
                activities
                    .Where(activity => activity.ClaimId == claim.Id)
                    .Select(activity => (DateTimeOffset?)activity.OccurredAt)
                    .Max()
                ?? claim.ReportedAt
            ),
            ("claimReference", true) => query.OrderBy(claim => claim.Reference),
            ("claimReference", false) => query.OrderByDescending(claim => claim.Reference),
            _ => query.OrderBy(claim => claim.Id),
        };

        return ordered.ThenBy(claim => claim.Id);
    }

    private sealed class ActivityTime
    {
        public ClaimId ClaimId { get; init; }

        public DateTimeOffset OccurredAt { get; init; }
    }

    private sealed record ClaimListProjection(
        ClaimId ClaimId,
        ClaimReference Reference,
        ClaimType Type,
        ClaimStatus Status,
        MarketCode Market,
        DateTimeOffset ReportedAt,
        DateTimeOffset LastActivityAt
    );

    private sealed record ClaimDetailProjection(
        ClaimId ClaimId,
        ClaimReference Reference,
        ClaimType Type,
        ClaimStatus Status,
        MarketCode Market,
        DateTimeOffset ReportedAt,
        DateTimeOffset LastActivityAt,
        string Description,
        int Version,
        string? PolicyReference
    );

    private sealed record ExposureProjection(
        Guid SnapshotId,
        ClaimId ClaimId,
        CurrencyCode Currency,
        decimal ReserveAmount,
        decimal PaidAmount,
        decimal RecoveryAmount,
        DateTimeOffset AsOf
    );
}
