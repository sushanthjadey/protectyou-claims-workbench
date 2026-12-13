using Microsoft.AspNetCore.Mvc;
using ProtectYou.Claims.Application.Claims.Communications;

namespace ProtectYou.Claims.Api.Claims;

/// <summary>Creates and retrieves internal claim communication records.</summary>
[ApiController]
[Route("api/v1/claims/{claimId}/communications")]
public sealed class ClaimCommunicationsController(IClaimCommunicationService communications)
    : ControllerBase
{
    /// <summary>Lists communication history for the local demo adjuster's claim.</summary>
    [HttpGet(Name = "listClaimCommunications")]
    [ProducesResponseType<IReadOnlyList<ClaimCommunicationResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(Guid claimId, CancellationToken cancellationToken)
    {
        var history = await communications
            .ListAsync(claimId, ClaimsDemoIdentity.AdjusterId, cancellationToken)
            .ConfigureAwait(false);
        return history is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Claim not found")
            : Ok(history);
    }

    /// <summary>Records an interaction; it does not send a message.</summary>
    [HttpPost(Name = "createClaimCommunication")]
    [Consumes("application/json")]
    [RequestSizeLimit(64 * 1024)]
    [ProducesResponseType<ClaimCommunicationResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        Guid claimId,
        [FromBody] CreateCommunicationRequest? request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken
    )
    {
        var errors = Validate(request);
        if (idempotencyKey?.Length > 100)
        {
            errors["Idempotency-Key"] = ["Idempotency-Key must be 100 characters or fewer."];
        }
        if (errors.Count > 0)
        {
            return ApiProblemResponses.ValidationProblem(this, errors);
        }

        var created = await communications
            .CreateAsync(claimId, ClaimsDemoIdentity.AdjusterId, request!, cancellationToken)
            .ConfigureAwait(false);
        _ = idempotencyKey; // The canonical header is accepted; deduplication semantics are not approved.

        return created is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Claim not found")
            : StatusCode(StatusCodes.Status201Created, created);
    }

    private static Dictionary<string, string[]> Validate(CreateCommunicationRequest? request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (request is null)
        {
            errors["request"] = ["A communication request body is required."];
            return errors;
        }

        if (string.IsNullOrWhiteSpace(request.Channel))
        {
            errors["channel"] = ["Channel is required."];
        }

        if (request.Direction is not ("inbound" or "outbound"))
        {
            errors["direction"] = ["Direction must be inbound or outbound."];
        }

        if (string.IsNullOrWhiteSpace(request.Summary))
        {
            errors["summary"] = ["Summary is required."];
        }
        else if (request.Summary.Length > 5000)
        {
            errors["summary"] = ["Summary must be 5000 characters or fewer."];
        }

        if (request.Subject?.Length > 200)
        {
            errors["subject"] = ["Subject must be 200 characters or fewer."];
        }

        return errors;
    }
}
