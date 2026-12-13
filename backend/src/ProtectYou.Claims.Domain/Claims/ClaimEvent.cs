namespace ProtectYou.Claims.Domain.Claims;

/// <summary>An immutable history entry for a claim status transition.</summary>
public sealed record ClaimEvent
{
    internal ClaimEvent(
        Guid eventId,
        ClaimId claimId,
        ClaimStatus previousStatus,
        ClaimStatus newStatus,
        string actorId,
        DateTimeOffset occurredAt,
        string? reason,
        string correlationId
    )
    {
        EventId = eventId;
        ClaimId = claimId;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        ActorId = actorId;
        OccurredAt = occurredAt;
        Reason = reason;
        CorrelationId = correlationId;
    }

    /// <summary>The event identity.</summary>
    public Guid EventId { get; }

    /// <summary>The owning claim identity.</summary>
    public ClaimId ClaimId { get; }

    /// <summary>The status before the transition.</summary>
    public ClaimStatus PreviousStatus { get; }

    /// <summary>The status after the transition.</summary>
    public ClaimStatus NewStatus { get; }

    /// <summary>The identity subject that performed the transition.</summary>
    public string ActorId { get; }

    /// <summary>The UTC instant when the transition occurred.</summary>
    public DateTimeOffset OccurredAt { get; }

    /// <summary>The transition reason, when required or supplied.</summary>
    public string? Reason { get; }

    /// <summary>The request correlation identifier.</summary>
    public string CorrelationId { get; }
}
