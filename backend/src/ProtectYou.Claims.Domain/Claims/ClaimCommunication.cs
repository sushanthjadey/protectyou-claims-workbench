namespace ProtectYou.Claims.Domain.Claims;

/// <summary>A recorded communication associated with a claim.</summary>
public sealed class ClaimCommunication
{
    /// <summary>Creates a communication record; it does not send a message.</summary>
    public ClaimCommunication(
        Guid id,
        ClaimId claimId,
        CommunicationDirection direction,
        string channel,
        DateTimeOffset occurredAt,
        Guid? repairerId = null
    )
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A communication identifier is required.", nameof(id));
        }

        if (!Enum.IsDefined(direction))
        {
            throw new ArgumentOutOfRangeException(nameof(direction));
        }

        if (repairerId == Guid.Empty)
        {
            throw new ArgumentException(
                "A repairer identifier cannot be empty.",
                nameof(repairerId)
            );
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(channel);
        Claim.RequireUtc(occurredAt, nameof(occurredAt));

        Id = id;
        ClaimId = claimId;
        Direction = direction;
        Channel = channel.Trim();
        OccurredAt = occurredAt;
        RepairerId = repairerId;
    }

    /// <summary>The communication identity.</summary>
    public Guid Id { get; }

    /// <summary>The owning claim.</summary>
    public ClaimId ClaimId { get; }

    /// <summary>Whether the recorded communication was inbound or outbound.</summary>
    public CommunicationDirection Direction { get; }

    /// <summary>The channel label, kept open until channel taxonomy is approved.</summary>
    public string Channel { get; }

    /// <summary>The UTC instant when the communication occurred.</summary>
    public DateTimeOffset OccurredAt { get; }

    /// <summary>The associated repairer, when one is known.</summary>
    public Guid? RepairerId { get; }
}
