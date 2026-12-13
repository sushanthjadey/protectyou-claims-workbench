using System.Text.Json.Serialization;

namespace ProtectYou.Claims.Application.Claims.Queries;

/// <summary>Dashboard counts for the claims assigned to the supplied adjuster.</summary>
public sealed record WorkbenchSummaryResponse(
    int TotalClaims,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        IReadOnlyDictionary<string, int>? CountsByStatus,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        ExposureSummaryResponse? Exposure
);

/// <summary>Read-only query for the current adjuster's workbench summary.</summary>
public interface IWorkbenchSummaryQueryService
{
    /// <summary>Returns claim totals and counts by approved lifecycle status.</summary>
    Task<WorkbenchSummaryResponse> GetAsync(
        string adjusterId,
        CancellationToken cancellationToken = default
    );
}
