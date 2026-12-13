using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Domain.Exceptions;

/// <summary>Indicates that a requested claim status transition is not allowed.</summary>
public sealed class InvalidClaimTransitionException : DomainRuleViolationException
{
    /// <summary>Creates an exception describing the invalid transition.</summary>
    public InvalidClaimTransitionException(ClaimStatus current, ClaimStatus requested)
        : base($"A claim cannot transition from {current} to {requested}.") { }
}
