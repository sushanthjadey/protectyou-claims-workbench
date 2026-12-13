namespace ProtectYou.Claims.Domain.Claims;

/// <summary>An immutable, time-stamped set of claim exposure measures.</summary>
public sealed class ExposureSnapshot
{
    private ExposureSnapshot() { }

    /// <summary>Creates an exposure snapshot without calculating or aggregating its measures.</summary>
    public ExposureSnapshot(Guid id, ClaimId claimId, ExposureAmounts amounts, DateTimeOffset asOf)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("An exposure snapshot identifier is required.", nameof(id));
        }

        ArgumentNullException.ThrowIfNull(amounts);
        Claim.RequireUtc(asOf, nameof(asOf));

        Id = id;
        ClaimId = claimId;
        Amounts = amounts;
        AsOf = asOf;
    }

    /// <summary>The snapshot identity.</summary>
    public Guid Id { get; private set; }

    /// <summary>The owning claim.</summary>
    public ClaimId ClaimId { get; private set; }

    /// <summary>The supplied exposure measures.</summary>
    public ExposureAmounts Amounts { get; private set; } = null!;

    /// <summary>The UTC valuation instant.</summary>
    public DateTimeOffset AsOf { get; private set; }
}
