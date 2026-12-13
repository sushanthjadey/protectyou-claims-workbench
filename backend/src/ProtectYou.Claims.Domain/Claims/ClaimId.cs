namespace ProtectYou.Claims.Domain.Claims;

/// <summary>Identifies a claim within the workbench.</summary>
public readonly record struct ClaimId(Guid Value)
{
    /// <summary>Creates a new claim identifier.</summary>
    public static ClaimId New() => new(Guid.NewGuid());
}
