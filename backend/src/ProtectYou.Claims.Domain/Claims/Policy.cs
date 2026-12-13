namespace ProtectYou.Claims.Domain.Claims;

/// <summary>A policy reference associated with a claim.</summary>
public sealed class Policy
{
    /// <summary>Creates a policy reference.</summary>
    public Policy(Guid id, string policyNumber)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A policy identifier is required.", nameof(id));
        }

        Id = id;
        PolicyNumber = NormalizePolicyNumber(policyNumber);
    }

    /// <summary>The internal policy identity.</summary>
    public Guid Id { get; }

    /// <summary>The policy number.</summary>
    public string PolicyNumber { get; }

    private static string NormalizePolicyNumber(string policyNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(policyNumber);
        return policyNumber.Trim();
    }
}
