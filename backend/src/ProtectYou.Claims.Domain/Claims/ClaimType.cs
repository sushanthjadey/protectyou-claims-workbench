namespace ProtectYou.Claims.Domain.Claims;

/// <summary>An opaque claim-type value until the product taxonomy is approved.</summary>
public sealed record ClaimType
{
    /// <summary>Creates a claim type without constraining the product's open taxonomy.</summary>
    public ClaimType(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    /// <summary>The configured claim-type value.</summary>
    public string Value { get; }
}
