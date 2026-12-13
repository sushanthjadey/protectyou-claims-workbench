namespace ProtectYou.Claims.Domain.ValueObjects;

/// <summary>
/// An exact decimal amount paired with its currency, without conversion or accounting rules.
/// </summary>
public sealed record Money
{
    // The approved PostgreSQL numeric(28,8) storage capacity allows 20 integral
    // digits and 8 fractional digits. This is a storage boundary, not a currency
    // rounding rule; values are rejected rather than rounded.
    private const decimal MaxPersistableAmount = 99999999999999999999.99999999m;

    private Money() { }

    /// <summary>
    /// Creates an exactly representable amount with an explicit currency.
    /// </summary>
    public Money(decimal amount, CurrencyCode currency)
    {
        ArgumentNullException.ThrowIfNull(currency);

        if (amount < -MaxPersistableAmount || amount > MaxPersistableAmount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                amount,
                "Amount must fit the approved PostgreSQL numeric(28,8) storage capacity."
            );
        }

        if (decimal.Round(amount, 8, MidpointRounding.ToZero) != amount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                amount,
                "Amount must be exactly representable with at most eight fractional digits."
            );
        }

        Amount = amount;
        Currency = currency;
    }

    /// <summary>The decimal amount.</summary>
    public decimal Amount { get; private set; }

    /// <summary>The amount's currency.</summary>
    public CurrencyCode Currency { get; private set; } = null!;
}
