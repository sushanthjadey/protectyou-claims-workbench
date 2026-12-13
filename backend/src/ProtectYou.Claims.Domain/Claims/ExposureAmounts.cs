using ProtectYou.Claims.Domain.ValueObjects;

namespace ProtectYou.Claims.Domain.Claims;

/// <summary>Currency-consistent reserve, paid and recovery measures for an exposure snapshot.</summary>
public sealed record ExposureAmounts
{
    private ExposureAmounts() { }

    /// <summary>Creates the three independently supplied exposure measures.</summary>
    public ExposureAmounts(Money reserve, Money paid, Money recovery)
    {
        ArgumentNullException.ThrowIfNull(reserve);
        ArgumentNullException.ThrowIfNull(paid);
        ArgumentNullException.ThrowIfNull(recovery);

        if (reserve.Currency != paid.Currency || reserve.Currency != recovery.Currency)
        {
            throw new ArgumentException("All exposure measures must use the same currency.");
        }

        Reserve = reserve;
        Paid = paid;
        Recovery = recovery;
    }

    /// <summary>The reserve measure.</summary>
    public Money Reserve { get; private set; } = null!;

    /// <summary>The paid measure.</summary>
    public Money Paid { get; private set; } = null!;

    /// <summary>The recovery measure.</summary>
    public Money Recovery { get; private set; } = null!;
}
