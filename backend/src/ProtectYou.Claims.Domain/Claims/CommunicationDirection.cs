namespace ProtectYou.Claims.Domain.Claims;

/// <summary>The direction of a recorded claim communication.</summary>
public enum CommunicationDirection
{
    /// <summary>The communication was received by the claims organization.</summary>
    Inbound,

    /// <summary>The communication was sent by the claims organization.</summary>
    Outbound,
}
