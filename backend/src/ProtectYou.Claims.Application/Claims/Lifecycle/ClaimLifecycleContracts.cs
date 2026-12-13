using ProtectYou.Claims.Application.Claims.Queries;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Application.Claims.Lifecycle;

/// <summary>Input required to perform an optimistic, audited claim status transition.</summary>
public sealed record ChangeClaimStatusCommand(
    ClaimStatus TargetStatus,
    int ExpectedVersion,
    DateTimeOffset OccurredAt,
    string CorrelationId,
    string? Reason
);

/// <summary>Claim event representation returned by the canonical activity API.</summary>
public sealed record ClaimEventResponse(
    Guid EventId,
    string EventType,
    DateTimeOffset OccurredAt,
    string ActorDisplay,
    string Summary
);

/// <summary>Application boundary for claim lifecycle commands and audit-history queries.</summary>
public interface IClaimLifecycleService
{
    /// <summary>
    /// Updates a claim owned by the supplied adjuster and returns its updated detail,
    /// or null when the claim is missing or outside the adjuster's scope.
    /// </summary>
    Task<ClaimDetailResponse?> ChangeStatusAsync(
        Guid claimId,
        string adjusterId,
        ChangeClaimStatusCommand command,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Lists a claim's status events for the supplied adjuster, or null when the claim is
    /// missing or outside the adjuster's scope.
    /// </summary>
    Task<IReadOnlyList<ClaimEventResponse>?> ListEventsAsync(
        Guid claimId,
        string adjusterId,
        CancellationToken cancellationToken = default
    );
}

/// <summary>Signals an optimistic-concurrency conflict detected by the persistence adapter.</summary>
public sealed class ClaimConcurrencyConflictException(int expectedVersion)
    : Exception("The claim was changed by another request. Refresh the claim and try again.")
{
    /// <summary>The version supplied by the caller.</summary>
    public int ExpectedVersion { get; } = expectedVersion;
}
