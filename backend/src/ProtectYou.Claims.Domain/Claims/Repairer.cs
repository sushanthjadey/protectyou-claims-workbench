namespace ProtectYou.Claims.Domain.Claims;

/// <summary>A repairer partner that may be referenced by claim communications.</summary>
public sealed class Repairer
{
    /// <summary>Creates a repairer identity.</summary>
    public Repairer(Guid id, string displayName)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A repairer identifier is required.", nameof(id));
        }

        Id = id;
        DisplayName = NormalizeDisplayName(displayName);
    }

    /// <summary>The internal repairer identity.</summary>
    public Guid Id { get; }

    /// <summary>The repairer display name.</summary>
    public string DisplayName { get; }

    private static string NormalizeDisplayName(string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        return displayName.Trim();
    }
}
