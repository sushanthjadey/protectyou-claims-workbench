namespace ProtectYou.Claims.Domain.Exceptions;

/// <summary>Indicates that a claim mutation used a stale expected version.</summary>
public sealed class StaleClaimVersionException : DomainRuleViolationException
{
    /// <summary>Creates an exception describing the expected and current versions.</summary>
    public StaleClaimVersionException(long expectedVersion, long actualVersion)
        : base($"The claim version is {actualVersion}, not the expected version {expectedVersion}.")
    { }
}
