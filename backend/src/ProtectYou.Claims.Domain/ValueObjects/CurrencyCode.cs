namespace ProtectYou.Claims.Domain.ValueObjects;

/// <summary>
/// A three-letter uppercase currency label matching the API shape without assuming a market code set.
/// </summary>
public sealed record CurrencyCode
{
    /// <summary>Creates a currency code value using the canonical API shape.</summary>
    public CurrencyCode(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        if (value.Length != 3 || value.Any(character => character is < 'A' or > 'Z'))
        {
            throw new ArgumentException(
                "Currency code must contain exactly three uppercase ASCII letters with no surrounding whitespace.",
                nameof(value)
            );
        }

        Value = value;
    }

    /// <summary>The three-letter currency label.</summary>
    public string Value { get; }
}
