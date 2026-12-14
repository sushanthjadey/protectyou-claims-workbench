using Microsoft.AspNetCore.Mvc;
using ProtectYou.Claims.Api.Claims;
using ProtectYou.Claims.Application.Markets;

namespace ProtectYou.Claims.Api.Markets;

/// <summary>Read-only market reference data for the local demo adjuster.</summary>
[ApiController]
[Route("api/v1/markets")]
public sealed class MarketsController(IMarketsQueryService markets) : ControllerBase
{
    /// <summary>Lists distinct market codes on claims assigned to the demo adjuster.</summary>
    [HttpGet(Name = "listMarkets")]
    [ProducesResponseType<IReadOnlyList<MarketResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MarketResponse>>> List(
        CancellationToken cancellationToken
    )
    {
        var result = await markets
            .GetAsync(ClaimsDemoIdentity.AdjusterId, cancellationToken)
            .ConfigureAwait(false);
        return Ok(result);
    }
}
