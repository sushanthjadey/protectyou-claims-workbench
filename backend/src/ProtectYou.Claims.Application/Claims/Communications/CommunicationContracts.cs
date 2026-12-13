using System.Text.Json.Serialization;

namespace ProtectYou.Claims.Application.Claims.Communications;

/// <summary>Submitted details for an internally recorded repairer interaction.</summary>
public sealed record CreateCommunicationRequest(
    string? RepairerReference,
    string Channel,
    string Direction,
    string? Subject,
    string Summary,
    DateTimeOffset? OccurredAt
);

/// <summary>Communication details and server-recording metadata.</summary>
public sealed record ClaimCommunicationResponse(
    Guid CommunicationId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? RepairerReference,
    string Channel,
    string Direction,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Subject,
    string Summary,
    DateTimeOffset? OccurredAt,
    DateTimeOffset RecordedAt,
    string RecordedBy
);

/// <summary>Persistence boundary for claim communication creation and history.</summary>
public interface IClaimCommunicationService
{
    /// <summary>Records an interaction for an assigned claim, or returns null if out of scope.</summary>
    Task<ClaimCommunicationResponse?> CreateAsync(
        Guid claimId,
        string adjusterId,
        CreateCommunicationRequest request,
        CancellationToken cancellationToken = default
    );

    /// <summary>Lists communication history for an assigned claim, or null if out of scope.</summary>
    Task<IReadOnlyList<ClaimCommunicationResponse>?> ListAsync(
        Guid claimId,
        string adjusterId,
        CancellationToken cancellationToken = default
    );
}
