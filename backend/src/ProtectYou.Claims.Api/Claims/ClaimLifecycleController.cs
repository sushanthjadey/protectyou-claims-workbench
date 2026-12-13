using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using ProtectYou.Claims.Application.Claims.Lifecycle;
using ProtectYou.Claims.Application.Claims.Queries;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.Exceptions;

namespace ProtectYou.Claims.Api.Claims;

/// <summary>Claim status updates and claim event history.</summary>
[ApiController]
[Route("api/v1/claims/{claimId}")]
public sealed class ClaimLifecycleController(IClaimLifecycleService lifecycle) : ControllerBase
{
    /// <summary>Changes claim status using the current aggregate version.</summary>
    [HttpPatch("status", Name = "updateClaimStatus")]
    [Consumes("application/json")]
    [ProducesResponseType<ClaimDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> UpdateStatus(
        Guid claimId,
        [FromBody] UpdateClaimStatusRequest? request,
        [FromHeader(Name = "If-Match"), Required] string? ifMatch,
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
            return ApiProblemResponses.ValidationProblem(this, errors);
        }

        _ = TryParseClaimStatus(request!.TargetStatus, out var targetStatus);
        var correlationId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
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
                .ChangeStatusAsync(
                    claimId,
                    ClaimsDemoIdentity.AdjusterId,
                    command,
                    cancellationToken
                )
                .ConfigureAwait(false);

            if (updatedClaim is null)
            {
                return Problem(statusCode: StatusCodes.Status404NotFound, title: "Claim not found");
            }

            Response.Headers.ETag = $"\"{updatedClaim.Version}\"";
            return Ok(updatedClaim);
        }
        catch (StaleClaimVersionException)
        {
            return Problem(
                statusCode: StatusCodes.Status412PreconditionFailed,
                title: "Claim version is stale",
                detail: "The claim has changed since it was retrieved. Refresh the claim and retry."
            );
        }
        catch (ClaimConcurrencyConflictException)
        {
            return Problem(
                statusCode: StatusCodes.Status412PreconditionFailed,
                title: "Claim version is stale",
                detail: "The claim was changed by another request. Refresh the claim and retry."
            );
        }
        catch (DomainRuleViolationException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Invalid claim status transition",
                detail: exception.Message
            );
        }
    }

    /// <summary>Lists status events for the current demo adjuster's claim.</summary>
    [HttpGet("events", Name = "listClaimEvents")]
    [ProducesResponseType<IReadOnlyList<ClaimEventResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListEvents(Guid claimId, CancellationToken cancellationToken)
    {
        var events = await lifecycle
            .ListEventsAsync(claimId, ClaimsDemoIdentity.AdjusterId, cancellationToken)
            .ConfigureAwait(false);

        return events is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Claim not found")
            : Ok(events);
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
