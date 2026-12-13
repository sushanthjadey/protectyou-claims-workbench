namespace ProtectYou.Claims.Domain.Claims;

/// <summary>A claim's display reference. Uniqueness is enforced at the agreed persistence scope.</summary>
public sealed record ClaimReference
{
    /// <summary>Creates a claim reference from a non-empty value.</summary>
    public ClaimReference(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    /// <summary>The normalized reference value.</summary>
    public string Value { get; }

    /// <inheritdoc />
    public override string ToString() => Value;
}
