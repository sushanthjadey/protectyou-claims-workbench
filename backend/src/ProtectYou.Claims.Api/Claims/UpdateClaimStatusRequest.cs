using System.ComponentModel.DataAnnotations;

namespace ProtectYou.Claims.Api.Claims;

/// <summary>Request body for the canonical claim-status update operation.</summary>
public sealed record UpdateClaimStatusRequest(
    [property: Required] string TargetStatus,
    [property: StringLength(1000)] string? Reason
);
