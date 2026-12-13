namespace ProtectYou.Claims.Domain.Claims;

/// <summary>The approved lifecycle status of a claim.</summary>
public enum ClaimStatus
{
    /// <summary>The claim has been reported.</summary>
    Reported,

    /// <summary>An adjuster is reviewing the claim.</summary>
    UnderReview,

    /// <summary>The claim is waiting for information.</summary>
    AwaitingInformation,

    /// <summary>The claim assessment has been approved.</summary>
    Approved,

    /// <summary>The claim assessment has been declined.</summary>
    Declined,

    /// <summary>The approved claim has been settled.</summary>
    Settled,

    /// <summary>The settled claim has been closed.</summary>
    Closed,
}
