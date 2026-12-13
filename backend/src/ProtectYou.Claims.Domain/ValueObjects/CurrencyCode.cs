namespace ProtectYou.Claims.Domain.ValueObjects;

/// <summary>A currency label without assuming an unapproved market code set.</summary>
public sealed record CurrencyCode
{
    /// <summary>Creates a currency code value.</summary>
    public CurrencyCode(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    /// <summary>The currency label.</summary>
    public string Value { get; }
}
