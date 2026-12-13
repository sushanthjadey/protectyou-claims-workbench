namespace ProtectYou.Claims.Domain.Claims;

/// <summary>A person or organization identity associated with claims.</summary>
public sealed class Claimant
{
    /// <summary>Creates a claimant with an internal identity and display name.</summary>
    public Claimant(Guid id, string displayName)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A claimant identifier is required.", nameof(id));
        }

        Id = id;
        DisplayName = NormalizeDisplayName(displayName);
    }

    /// <summary>The internal claimant identity.</summary>
    public Guid Id { get; }

    /// <summary>The claimant display name.</summary>
    public string DisplayName { get; }

    private static string NormalizeDisplayName(string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        return displayName.Trim();
    }
}
