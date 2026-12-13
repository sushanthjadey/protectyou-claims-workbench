using Microsoft.AspNetCore.Mvc;
using ProtectYou.Claims.Application.Claims.Queries;

namespace ProtectYou.Claims.Api.Claims;

/// <summary>Read operations for the local adjuster workbench.</summary>
[ApiController]
[Route("api/v1/workbench")]
public sealed class WorkbenchSummaryController(IWorkbenchSummaryQueryService queries)
    : ControllerBase
{
    /// <summary>Returns counts and other approved summary values for the demo adjuster.</summary>
    [HttpGet("summary", Name = "getWorkbenchSummary")]
    [ProducesResponseType<WorkbenchSummaryResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkbenchSummaryResponse>> GetSummary(
        CancellationToken cancellationToken
    ) =>
        await queries
            .GetAsync(ClaimsDemoIdentity.AdjusterId, cancellationToken)
            .ConfigureAwait(false);
}
