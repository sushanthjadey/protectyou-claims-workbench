using System.Globalization;
using ProtectYou.Claims.Application.Claims.Queries;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Api.Claims;

/// <summary>Maps the approved read-only Claims API operations.</summary>
internal static class ClaimsQueryEndpoints
{
    public static RouteGroupBuilder MapClaimsQueryEndpoints(
        this IEndpointRouteBuilder endpoints,
        string demoAdjusterId
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(demoAdjusterId);

        var group = endpoints.MapGroup("/api/v1").WithTags("Claims");

        group
            .MapGet(
                "/claims",
                (
                    string? search,
                    string? status,
                    string? claimType,
                    string? marketCode,
                    string? page,
                    string? pageSize,
                    string? sort,
                    string? direction,
                    IClaimsQueryService queries,
                    CancellationToken cancellationToken
                ) =>
                    ListClaims(
                        search,
                        status,
                        claimType,
                        marketCode,
                        page,
                        pageSize,
                        sort,
                        direction,
                        queries,
                        demoAdjusterId,
                        cancellationToken
                    )
            )
            .WithName("listClaims")
            .Produces<PagedClaimsResponse>(StatusCodes.Status200OK);

        group
            .MapGet(
                "/claims/{claimId:guid}",
                async Task<IResult> (
                    Guid claimId,
                    IClaimsQueryService queries,
                    HttpContext httpContext,
                    CancellationToken cancellationToken
                ) =>
                {
                    var claim = await queries
                        .GetAsync(claimId, demoAdjusterId, cancellationToken)
                        .ConfigureAwait(false);
                    if (claim is null)
                    {
                        return Results.Problem(
                            statusCode: StatusCodes.Status404NotFound,
                            title: "Claim not found"
                        );
                    }

                    httpContext.Response.Headers.ETag = $"\"{claim.Version}\"";
                    return Results.Ok(claim);
                }
            )
            .WithName("getClaim")
            .Produces<ClaimDetailResponse>(StatusCodes.Status200OK);

        return group;
    }

    private static async Task<IResult> ListClaims(
        string? search,
        string? status,
        string? claimType,
        string? marketCode,
        string? page,
        string? pageSize,
        string? sort,
        string? direction,
        IClaimsQueryService queries,
        string adjusterId,
        CancellationToken cancellationToken
    )
    {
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
            return Results.ValidationProblem(errors, statusCode: StatusCodes.Status400BadRequest);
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
            .ListAsync(criteria, adjusterId, cancellationToken)
            .ConfigureAwait(false);
        return Results.Ok(response);
    }

    private static bool IsClaimStatus(string value) =>
        Enum.GetNames<ClaimStatus>().Contains(value, StringComparer.OrdinalIgnoreCase);
}

/// <summary>Identity used only by the Development-only local demo API.</summary>
internal static class ClaimsDemoIdentity
{
    public const string AdjusterId = "demo-adjuster";
}
