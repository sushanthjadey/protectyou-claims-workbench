namespace ProtectYou.Claims.Api.Claims;

/// <summary>Request body for the canonical claim-status update operation.</summary>
public sealed record UpdateClaimStatusRequest(string TargetStatus, string? Reason);
