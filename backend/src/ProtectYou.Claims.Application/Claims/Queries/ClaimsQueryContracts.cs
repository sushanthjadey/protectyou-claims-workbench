using System.Text.Json.Serialization;

namespace ProtectYou.Claims.Application.Claims.Queries;

/// <summary>Validated paging and filtering criteria for the claims list.</summary>
public sealed record ClaimsQueryCriteria(
    string? Search,
    string? Status,
    string? ClaimType,
    string? MarketCode,
    int Page,
    int PageSize,
    string Sort,
    string Direction
);

/// <summary>A page of claims matching the supplied criteria.</summary>
public sealed record PagedClaimsResponse(
    IReadOnlyList<ClaimListItemResponse> Items,
    int Page,
    int PageSize,
    int TotalCount
);

/// <summary>Claim data returned by the list and detail operations.</summary>
public sealed record ClaimListItemResponse(
    Guid ClaimId,
    string ClaimReference,
    string ClaimType,
    string Status,
    string MarketCode,
    DateTimeOffset ReportedAt,
    DateTimeOffset LastActivityAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        ExposureSummaryResponse? Exposure
);

/// <summary>Optional monetary exposure values from the latest persisted snapshot.</summary>
public sealed record ExposureSummaryResponse(
    string CurrencyCode,
    decimal ReserveAmount,
    decimal PaidAmount,
    decimal RecoveryAmount,
    DateTimeOffset AsOf,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        decimal? OutstandingAmount = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? IsStale = null
);

/// <summary>Available persisted details for a single claim.</summary>
public sealed record ClaimDetailResponse(
    Guid ClaimId,
    string ClaimReference,
    string ClaimType,
    string Status,
    string MarketCode,
    DateTimeOffset ReportedAt,
    DateTimeOffset LastActivityAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        ExposureSummaryResponse? Exposure,
    string Description,
    int Version,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? PolicyReference,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        DateTimeOffset? LossDate = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        ClaimantSummaryResponse? Claimant = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        IReadOnlyList<string>? AllowedTransitions = null
);

/// <summary>Optional claimant display data included in the canonical claim detail schema.</summary>
public sealed record ClaimantSummaryResponse(string DisplayName);

/// <summary>Read-only query operations for the Claims module.</summary>
public interface IClaimsQueryService
{
    /// <summary>Returns a page of claims assigned to the supplied adjuster identity.</summary>
    Task<PagedClaimsResponse> ListAsync(
        ClaimsQueryCriteria criteria,
        string adjusterId,
        CancellationToken cancellationToken = default
    );

    /// <summary>Returns an assigned claim's detail, or null if it is outside the adjuster's scope.</summary>
    Task<ClaimDetailResponse?> GetAsync(
        Guid claimId,
        string adjusterId,
        CancellationToken cancellationToken = default
    );
}
