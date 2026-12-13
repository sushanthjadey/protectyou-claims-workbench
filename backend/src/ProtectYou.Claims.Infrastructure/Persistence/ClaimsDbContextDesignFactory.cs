using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace ProtectYou.Claims.Infrastructure.Persistence;

/// <summary>Creates the context for EF tooling using environment or local user-secret settings.</summary>
public sealed class ClaimsDbContextDesignFactory : IDesignTimeDbContextFactory<ClaimsDbContext>
{
    /// <inheritdoc />
    public ClaimsDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets("ProtectYou.Claims.Api")
            .Build();

        var connectionString = Environment.GetEnvironmentVariable(
            "ConnectionStrings__ClaimsDatabase"
        ) ?? configuration.GetConnectionString("ClaimsDatabase");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set ConnectionStrings:ClaimsDatabase in API user secrets or "
                    + "ConnectionStrings__ClaimsDatabase before running EF tooling."
            );
        }

        var options = new DbContextOptionsBuilder<ClaimsDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ClaimsDbContext(options);
    }
}
