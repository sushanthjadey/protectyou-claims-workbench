namespace ProtectYou.Claims.Domain.Claims;

/// <summary>Identifies an adjuster assigned to a claim.</summary>
public sealed record AdjusterId
{
    /// <summary>Creates an adjuster identifier from an identity subject.</summary>
    public AdjusterId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    /// <summary>The identity subject.</summary>
    public string Value { get; }
}
