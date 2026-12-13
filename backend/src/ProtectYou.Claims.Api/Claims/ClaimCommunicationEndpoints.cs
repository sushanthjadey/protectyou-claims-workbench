using Microsoft.AspNetCore.Mvc;
using ProtectYou.Claims.Application.Claims.Communications;

namespace ProtectYou.Claims.Api.Claims;

/// <summary>Maps the canonical claim communication history and record operations.</summary>
internal static class ClaimCommunicationEndpoints
{
    public static RouteGroupBuilder MapClaimCommunicationEndpoints(
        this IEndpointRouteBuilder endpoints,
        string demoAdjusterId
    )
    {
        var group = endpoints
            .MapGroup("/api/v1/claims/{claimId:guid}/communications")
            .WithTags("Communications");

        group
            .MapGet(
                "",
                async Task<IResult> (
                    Guid claimId,
                    IClaimCommunicationService communications,
                    CancellationToken cancellationToken
                ) =>
                {
                    var history = await communications
                        .ListAsync(claimId, demoAdjusterId, cancellationToken)
                        .ConfigureAwait(false);
                    return history is null
                        ? Results.Problem(statusCode: 404, title: "Claim not found")
                        : Results.Ok(history);
                }
            )
            .WithName("listClaimCommunications")
            .Produces<IReadOnlyList<ClaimCommunicationResponse>>(StatusCodes.Status200OK);

        group
            .MapPost(
                "",
                async Task<IResult> (
                    Guid claimId,
                    CreateCommunicationRequest? request,
                    [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
                    IClaimCommunicationService communications,
                    CancellationToken cancellationToken
                ) =>
                {
                    var errors = Validate(request);
                    if (idempotencyKey?.Length > 100)
                    {
                        errors["Idempotency-Key"] =
                        [
                            "Idempotency-Key must be 100 characters or fewer.",
                        ];
                    }
                    if (errors.Count > 0)
                    {
                        return Results.ValidationProblem(errors);
                    }

                    var created = await communications
                        .CreateAsync(claimId, demoAdjusterId, request!, cancellationToken)
                        .ConfigureAwait(false);
                    _ = idempotencyKey; // The canonical header is accepted; deduplication semantics are not approved.

                    return created is null
                        ? Results.Problem(statusCode: 404, title: "Claim not found")
                        : Results.Json(created, statusCode: StatusCodes.Status201Created);
                }
            )
            .WithName("createClaimCommunication")
            .Accepts<CreateCommunicationRequest>("application/json")
            .Produces<ClaimCommunicationResponse>(StatusCodes.Status201Created);

        return group;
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
