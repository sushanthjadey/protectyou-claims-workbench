using ProtectYou.Claims.Application.Claims.Queries;

namespace ProtectYou.Claims.Api.Claims;

/// <summary>Maps the approved workbench summary read operation.</summary>
internal static class WorkbenchSummaryEndpoints
{
    public static RouteGroupBuilder MapWorkbenchSummaryEndpoints(
        this IEndpointRouteBuilder endpoints,
        string demoAdjusterId
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(demoAdjusterId);

        var group = endpoints.MapGroup("/api/v1").WithTags("Workbench");

        group.MapGet(
                "/workbench/summary",
                async Task<WorkbenchSummaryResponse> (
                    IWorkbenchSummaryQueryService queries,
                    CancellationToken cancellationToken
                ) =>
                    await queries
                        .GetAsync(demoAdjusterId, cancellationToken)
                        .ConfigureAwait(false)
            )
            .WithName("getWorkbenchSummary")
            .Produces<WorkbenchSummaryResponse>(StatusCodes.Status200OK);

        return group;
    }
}
