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
        Guid? repairerId,
        string? repairerReference,
        string? subject,
        string summary,
        DateTimeOffset recordedAt,
        string recordedBy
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
        Claim.RequireUtc(recordedAt, nameof(recordedAt));
        ArgumentException.ThrowIfNullOrWhiteSpace(summary);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedBy);
        if (subject?.Length > 200)
        {
            throw new ArgumentOutOfRangeException(nameof(subject));
        }
        if (summary.Length > 5000)
        {
            throw new ArgumentOutOfRangeException(nameof(summary));
        }

        Id = id;
        ClaimId = claimId;
        Direction = direction;
        Channel = channel.Trim();
        OccurredAt = occurredAt;
        RepairerId = repairerId;
        RepairerReference = NormalizeOptional(repairerReference);
        Subject = NormalizeOptional(subject);
        Summary = summary.Trim();
        RecordedAt = recordedAt;
        RecordedBy = recordedBy.Trim();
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

    /// <summary>The repairer reference supplied with this recorded interaction.</summary>
    public string? RepairerReference { get; }

    /// <summary>The optional interaction subject.</summary>
    public string? Subject { get; }

    /// <summary>A short summary of the interaction; this record does not send a message.</summary>
    public string Summary { get; }

    /// <summary>The UTC instant at which this record was saved.</summary>
    public DateTimeOffset RecordedAt { get; }

    /// <summary>The adjuster identity that recorded this interaction.</summary>
    public string RecordedBy { get; }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
