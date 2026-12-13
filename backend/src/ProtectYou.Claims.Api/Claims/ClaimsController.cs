using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using ProtectYou.Claims.Application.Claims.Queries;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Api.Claims;

/// <summary>Read-only claim search and detail operations.</summary>
[ApiController]
[Route("api/v1/claims")]
public sealed class ClaimsController(IClaimsQueryService queries) : ControllerBase
{
    /// <summary>Lists claims available to the local demo adjuster.</summary>
    [HttpGet(Name = "listClaims")]
    [ProducesResponseType<PagedClaimsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] string? claimType,
        [FromQuery] string? marketCode,
        [FromQuery] string? page,
        [FromQuery] string? pageSize,
        [FromQuery] string? sort,
        [FromQuery] string? direction,
        CancellationToken cancellationToken
    )
    {
        // MVC normalizes an explicitly empty query value to null; keep the wire value so
        // empty sort/direction/page values remain distinguishable from omitted parameters.
        search = ReadQueryValue(nameof(search));
        status = ReadQueryValue(nameof(status));
        claimType = ReadQueryValue(nameof(claimType));
        marketCode = ReadQueryValue(nameof(marketCode));
        page = ReadQueryValue(nameof(page));
        pageSize = ReadQueryValue(nameof(pageSize));
        sort = ReadQueryValue(nameof(sort));
        direction = ReadQueryValue(nameof(direction));

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (search is { Length: > 100 })
        {
            errors[nameof(search)] = ["Search must be 100 characters or fewer."];
        }

        if (status is not null && !IsClaimStatus(status))
        {
            errors[nameof(status)] = ["Status is not a recognized claim status."];
        }

        if (claimType is not null && string.IsNullOrWhiteSpace(claimType))
        {
            errors[nameof(claimType)] = ["Claim type cannot be empty."];
        }

        if (marketCode is { Length: > 10 })
        {
            errors[nameof(marketCode)] = ["Market code must be 10 characters or fewer."];
        }

        if (marketCode is not null && string.IsNullOrWhiteSpace(marketCode))
        {
            errors[nameof(marketCode)] = ["Market code cannot be empty."];
        }

        var requestedPage = 1;
        if (page is not null)
        {
            if (
                !int.TryParse(
                    page,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out requestedPage
                )
            )
            {
                errors[nameof(page)] = ["Page must be a positive integer."];
            }
            else if (requestedPage < 1)
            {
                errors[nameof(page)] = ["Page must be at least 1."];
            }
        }

        var requestedPageSize = 20;
        if (pageSize is not null)
        {
            if (
                !int.TryParse(
                    pageSize,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out requestedPageSize
                )
            )
            {
                errors[nameof(pageSize)] = ["Page size must be an integer."];
            }
            else if (requestedPageSize is < 1 or > 100)
            {
                errors[nameof(pageSize)] = ["Page size must be between 1 and 100."];
            }
        }

        var requestedSort = sort ?? "lastActivityAt";
        if (requestedSort is not ("reportedAt" or "lastActivityAt" or "claimReference"))
        {
            errors[nameof(sort)] = ["Sort must be reportedAt, lastActivityAt or claimReference."];
        }

        var requestedDirection = direction ?? "desc";
        if (requestedDirection is not ("asc" or "desc"))
        {
            errors[nameof(direction)] = ["Direction must be asc or desc."];
        }

        if (
            requestedPage >= 1
            && requestedPageSize is >= 1 and <= 100
            && ((long)requestedPage - 1) * requestedPageSize > int.MaxValue
        )
        {
            errors[nameof(page)] = ["The requested page offset is too large."];
        }

        if (errors.Count > 0)
        {
            return ApiProblemResponses.ValidationProblem(this, errors);
        }

        var criteria = new ClaimsQueryCriteria(
            string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
            string.IsNullOrWhiteSpace(status) ? null : status,
            string.IsNullOrWhiteSpace(claimType) ? null : claimType.Trim(),
            string.IsNullOrWhiteSpace(marketCode) ? null : marketCode.Trim(),
            requestedPage,
            requestedPageSize,
            requestedSort,
            requestedDirection
        );

        var response = await queries
            .ListAsync(criteria, ClaimsDemoIdentity.AdjusterId, cancellationToken)
            .ConfigureAwait(false);
        return Ok(response);
    }

    /// <summary>Returns the claim detail in the local demo adjuster's scope.</summary>
    [HttpGet("{claimId}", Name = "getClaim")]
    [ProducesResponseType<ClaimDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid claimId, CancellationToken cancellationToken)
    {
        var claim = await queries
            .GetAsync(claimId, ClaimsDemoIdentity.AdjusterId, cancellationToken)
            .ConfigureAwait(false);
        if (claim is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Claim not found");
        }

        Response.Headers.ETag = $"\"{claim.Version}\"";
        return Ok(claim);
    }

    private static bool IsClaimStatus(string value) =>
        Enum.GetNames<ClaimStatus>().Contains(value, StringComparer.OrdinalIgnoreCase);

    private string? ReadQueryValue(string name) =>
        Request.Query.TryGetValue(name, out var value) ? value.ToString() : null;
}

/// <summary>Identity used only by the Development-only local demo API.</summary>
internal static class ClaimsDemoIdentity
{
    public const string AdjusterId = "demo-adjuster";
}
