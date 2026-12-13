namespace ProtectYou.Claims.Domain.ValueObjects;

/// <summary>An amount paired with its currency, without conversion or accounting rules.</summary>
public sealed record Money
{
    private Money() { }

    /// <summary>Creates an amount with an explicit currency.</summary>
    public Money(decimal amount, CurrencyCode currency)
    {
        ArgumentNullException.ThrowIfNull(currency);
        Amount = amount;
        Currency = currency;
    }

    /// <summary>The decimal amount.</summary>
    public decimal Amount { get; private set; }

    /// <summary>The amount's currency.</summary>
    public CurrencyCode Currency { get; private set; } = null!;
}
