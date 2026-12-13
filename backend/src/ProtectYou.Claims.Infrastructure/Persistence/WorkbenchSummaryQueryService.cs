using Microsoft.EntityFrameworkCore;
using ProtectYou.Claims.Application.Claims.Queries;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Infrastructure.Persistence;

/// <summary>Builds an adjuster-scoped dashboard summary using one grouped database query.</summary>
internal sealed class WorkbenchSummaryQueryService(ClaimsDbContext db)
    : IWorkbenchSummaryQueryService
{
    public async Task<WorkbenchSummaryResponse> GetAsync(
        string adjusterId,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(adjusterId);

        var groupedCounts = await db
            .Claims.AsNoTracking()
            .Where(claim => claim.AssignedAdjuster == new AdjusterId(adjusterId))
            .GroupBy(claim => claim.Status)
            .Select(group => new StatusCount(group.Key, group.Count()))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var countsByStatus = groupedCounts.ToDictionary(item => item.Status, item => item.Count);
        var statusCounts = Enum.GetValues<ClaimStatus>()
            .ToDictionary(
                status => status.ToString(),
                status => countsByStatus.GetValueOrDefault(status)
            );

        var totalClaims = groupedCounts.Sum(item => item.Count);

        // The canonical dashboard response has one optional ExposureSummary. It cannot safely
        // represent a multi-currency caseload, and no cross-claim financial aggregation rule or
        // FX strategy is approved. Keep exposure omitted until those decisions are made.
        return new WorkbenchSummaryResponse(totalClaims, statusCounts, Exposure: null);
    }

    private sealed record StatusCount(ClaimStatus Status, int Count);
}
