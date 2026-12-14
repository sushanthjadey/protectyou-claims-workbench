namespace ProtectYou.Claims.Application.Markets;

/// <summary>Market code and display label exposed by the workbench API.</summary>
public sealed record MarketResponse(string Code, string DisplayName);

/// <summary>Read-only market reference query for an adjuster's assigned claims.</summary>
public interface IMarketsQueryService
{
    /// <summary>Returns distinct market codes represented in the adjuster's assigned claims.</summary>
    Task<IReadOnlyList<MarketResponse>> GetAsync(
        string adjusterId,
        CancellationToken cancellationToken = default
    );
}
