namespace ProtectYou.Claims.Domain.Claims;

/// <summary>An opaque market code until the six-market code set is approved.</summary>
public sealed record MarketCode
{
    /// <summary>Creates a market code without assuming a market-specific code set.</summary>
    public MarketCode(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    /// <summary>The configured market code.</summary>
    public string Value { get; }
}
