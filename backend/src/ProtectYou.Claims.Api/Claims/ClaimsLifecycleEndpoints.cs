using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using ProtectYou.Claims.Application.Claims.Lifecycle;
using ProtectYou.Claims.Application.Claims.Queries;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.Exceptions;

namespace ProtectYou.Claims.Api.Claims;

/// <summary>Maps the canonical claim status update and claim event-history operations.</summary>
internal static class ClaimsLifecycleEndpoints
{
    public static RouteGroupBuilder MapClaimsLifecycleEndpoints(
        this IEndpointRouteBuilder endpoints,
        string demoAdjusterId
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(demoAdjusterId);

        var group = endpoints.MapGroup("/api/v1");

        group.MapPatch(
                "/claims/{claimId:guid}/status",
                async Task<IResult>(
                    Guid claimId,
                    UpdateClaimStatusRequest request,
                    [FromHeader(Name = "If-Match"), Required] string? ifMatch,
                    IClaimLifecycleService lifecycle,
                    HttpContext httpContext,
                    CancellationToken cancellationToken
                ) =>
                    await UpdateStatusAsync(
                            claimId,
                            request,
                            ifMatch,
                            lifecycle,
                            demoAdjusterId,
                            httpContext,
                            cancellationToken
                        )
                        .ConfigureAwait(false)
            )
            .WithName("updateClaimStatus")
            .WithTags("Claims")
            .Accepts<UpdateClaimStatusRequest>("application/json")
            .Produces<ClaimDetailResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status412PreconditionFailed);

        group.MapGet(
                "/claims/{claimId:guid}/events",
                async Task<IResult>(
                    Guid claimId,
                    IClaimLifecycleService lifecycle,
                    CancellationToken cancellationToken
                ) =>
                {
                    var events = await lifecycle
                        .ListEventsAsync(claimId, demoAdjusterId, cancellationToken)
                        .ConfigureAwait(false);

                    return events is null
                        ? Results.Problem(
                            statusCode: StatusCodes.Status404NotFound,
                            title: "Claim not found"
                        )
                        : Results.Ok(events);
                }
            )
            .WithName("listClaimEvents")
            .WithTags("Claim Activity")
            .Produces<IReadOnlyList<ClaimEventResponse>>(StatusCodes.Status200OK);

        return group;
    }

    private static async Task<IResult> UpdateStatusAsync(
        Guid claimId,
        UpdateClaimStatusRequest? request,
        string? ifMatch,
        IClaimLifecycleService lifecycle,
        string adjusterId,
        HttpContext httpContext,
        CancellationToken cancellationToken
    )
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        if (!TryParseStrongVersionEtag(ifMatch, out var expectedVersion))
        {
            errors["If-Match"] = ["If-Match must contain the current strong claim version ETag."];
        }

        if (request is null || string.IsNullOrWhiteSpace(request.TargetStatus))
        {
            errors["targetStatus"] = ["A target claim status is required."];
        }
        else if (!TryParseClaimStatus(request.TargetStatus, out _))
        {
            errors["targetStatus"] = ["Target status is not an approved claim lifecycle status."];
        }

        if (request?.Reason is { Length: > 1000 })
        {
            errors["reason"] = ["Reason must be 1000 characters or fewer."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors, statusCode: StatusCodes.Status400BadRequest);
        }

        _ = TryParseClaimStatus(request!.TargetStatus, out var targetStatus);
        var correlationId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        var command = new ChangeClaimStatusCommand(
            targetStatus,
            expectedVersion,
            DateTimeOffset.UtcNow,
            correlationId,
            request.Reason
        );

        try
        {
            var updatedClaim = await lifecycle
                .ChangeStatusAsync(claimId, adjusterId, command, cancellationToken)
                .ConfigureAwait(false);

            if (updatedClaim is null)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Claim not found"
                );
            }

            httpContext.Response.Headers.ETag = $"\"{updatedClaim.Version}\"";
            return Results.Ok(updatedClaim);
        }
        catch (StaleClaimVersionException)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status412PreconditionFailed,
                title: "Claim version is stale",
                detail: "The claim has changed since it was retrieved. Refresh the claim and retry."
            );
        }
        catch (ClaimConcurrencyConflictException)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status412PreconditionFailed,
                title: "Claim version is stale",
                detail: "The claim was changed by another request. Refresh the claim and retry."
            );
        }
        catch (DomainRuleViolationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Invalid claim status transition",
                detail: exception.Message
            );
        }
    }

    private static bool TryParseStrongVersionEtag(string? value, out int version)
    {
        version = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var etag = value.Trim();
        if (etag.Length < 3 || etag[0] != '"' || etag[^1] != '"')
        {
            return false;
        }

        if (
            !int.TryParse(
                etag.AsSpan(1, etag.Length - 2),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out version
            )
            || version < 0
        )
        {
            return false;
        }

        return string.Equals(
            etag,
            $"\"{version.ToString(CultureInfo.InvariantCulture)}\"",
            StringComparison.Ordinal
        );
    }

    private static bool TryParseClaimStatus(string value, out ClaimStatus status)
    {
        status = default;
        return Enum.TryParse(value, ignoreCase: false, out status)
            && Enum.IsDefined(status)
            && string.Equals(Enum.GetName(status), value, StringComparison.Ordinal);
    }
}
