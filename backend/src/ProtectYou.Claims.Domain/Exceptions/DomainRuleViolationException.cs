namespace ProtectYou.Claims.Domain.Exceptions;

/// <summary>Represents an attempted operation that violates a domain rule.</summary>
public class DomainRuleViolationException : InvalidOperationException
{
    /// <summary>Creates an exception with a domain-specific explanation.</summary>
    public DomainRuleViolationException(string message)
        : base(message) { }
}
