using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProtectYou.Claims.Application.Claims.Communications;
using ProtectYou.Claims.Application.Claims.Lifecycle;
using ProtectYou.Claims.Application.Claims.Queries;
using ProtectYou.Claims.Application.Documents;
using ProtectYou.Claims.Application.Markets;
using ProtectYou.Claims.Infrastructure.Documents;

namespace ProtectYou.Claims.Infrastructure.Persistence;

/// <summary>Registers the PostgreSQL persistence adapter.</summary>
public static class ClaimsPersistenceServiceCollectionExtensions
{
    /// <summary>Adds the claims context backed by PostgreSQL.</summary>
    public static IServiceCollection AddClaimsPersistence(
        this IServiceCollection services,
        string connectionString
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<ClaimsDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IClaimsQueryService, ClaimsQueryService>();
        services.AddScoped<IClaimLifecycleService, ClaimsLifecycleService>();
        services.AddScoped<IClaimCommunicationService, ClaimCommunicationService>();
        services.AddScoped<IWorkbenchSummaryQueryService, WorkbenchSummaryQueryService>();
        services.AddScoped<IMarketsQueryService, MarketsQueryService>();
        services.AddScoped<IClaimDocumentService, ClaimDocumentService>();
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        return services;
    }
}
