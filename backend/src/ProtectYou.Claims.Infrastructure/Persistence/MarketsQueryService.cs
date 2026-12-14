using Microsoft.EntityFrameworkCore;
using ProtectYou.Claims.Application.Markets;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Infrastructure.Persistence;

/// <summary>Reads distinct market codes represented in an adjuster's assigned claims.</summary>
internal sealed class MarketsQueryService(ClaimsDbContext db) : IMarketsQueryService
{
    public async Task<IReadOnlyList<MarketResponse>> GetAsync(
        string adjusterId,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(adjusterId);

        var markets = await db
            .Claims.AsNoTracking()
            .Where(claim => claim.AssignedAdjuster == new AdjusterId(adjusterId))
            .Select(claim => claim.Market)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return markets
            .OrderBy(market => market.Value, StringComparer.Ordinal)
            .Select(market => new MarketResponse(market.Value, market.Value))
            .ToArray();
    }
}
