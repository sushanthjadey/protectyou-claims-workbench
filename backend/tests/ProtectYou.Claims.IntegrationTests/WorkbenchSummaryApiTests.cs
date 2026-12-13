using System.Net;
using System.Text.Json;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.IntegrationTests;

/// <summary>PostgreSQL-backed tests for the approved workbench summary operation.</summary>
public sealed class WorkbenchSummaryApiTests : IClassFixture<ClaimsQueryApiFixture>
{
    private readonly ClaimsQueryApiFixture _fixture;

    /// <summary>Creates tests using the configured PostgreSQL test database.</summary>
    public WorkbenchSummaryApiTests(ClaimsQueryApiFixture fixture) => _fixture = fixture;

    /// <summary>
    /// Aggregates assigned claim counts by approved status and omits unapproved financial totals.
    /// </summary>
    [PostgreSqlFact]
    public async Task SummaryQuery_ReturnsExactCountsForTheRequestedAdjusterScope()
    {
        var adjusterId = $"summary-adjuster-{Guid.NewGuid():N}";
        var reported = await _fixture.SeedClaimAsync(
            $"summary-reported-{Guid.NewGuid():N}",
            "GB",
            "summary-test",
            adjusterId
        );
        var underReview = await _fixture.SeedClaimAsync(
            $"summary-review-{Guid.NewGuid():N}",
            "GB",
            "summary-test",
            adjusterId,
            ClaimStatus.UnderReview
        );
        var outsideScope = await _fixture.SeedClaimAsync(
            $"summary-other-{Guid.NewGuid():N}",
            "US",
            "summary-test",
            $"other-adjuster-{Guid.NewGuid():N}"
        );

        // These in-scope snapshots deliberately use different currencies. Dashboard amounts
        // must stay omitted until cross-claim aggregation and multi-currency policy are approved.
        await _fixture.AddExposureSnapshotAsync(reported.Id, currencyCode: "GBP");
        await _fixture.AddExposureSnapshotAsync(underReview.Id, currencyCode: "USD");
        await _fixture.AddExposureSnapshotAsync(outsideScope.Id, currencyCode: "EUR");

        var summary = await _fixture.GetWorkbenchSummaryAsync(adjusterId);

        Assert.Equal(2, summary.TotalClaims);
        Assert.NotNull(summary.CountsByStatus);
        Assert.Equal(1, summary.CountsByStatus[ClaimStatus.Reported.ToString()]);
        Assert.Equal(1, summary.CountsByStatus[ClaimStatus.UnderReview.ToString()]);
        Assert.Equal(0, summary.CountsByStatus[ClaimStatus.AwaitingInformation.ToString()]);
        Assert.Equal(0, summary.CountsByStatus[ClaimStatus.Approved.ToString()]);
        Assert.Equal(0, summary.CountsByStatus[ClaimStatus.Declined.ToString()]);
        Assert.Equal(0, summary.CountsByStatus[ClaimStatus.Settled.ToString()]);
        Assert.Equal(0, summary.CountsByStatus[ClaimStatus.Closed.ToString()]);
        Assert.Null(summary.Exposure);
    }

    /// <summary>Maps the canonical summary route without an unapproved financial aggregate.</summary>
    [PostgreSqlFact]
    public async Task GetWorkbenchSummary_ReturnsContractResponse()
    {
        using var response = await _fixture.Client.GetAsync("/api/v1/workbench/summary");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("totalClaims").GetInt32() >= 0);
        Assert.True(body.RootElement.TryGetProperty("countsByStatus", out var counts));
        Assert.Equal(7, counts.EnumerateObject().Count());
        Assert.False(body.RootElement.TryGetProperty("exposure", out _));
    }

    /// <summary>Returns latest per-claim measures without deriving liability.</summary>
    [PostgreSqlFact]
    public async Task ListClaims_ReturnsLatestCurrencyAwareExposureMeasures()
    {
        var marker = Guid.NewGuid().ToString("N");
        var claim = await _fixture.SeedClaimAsync(
            $"summary-exposure-{marker}",
            "GB",
            "summary-exposure-test",
            "demo-adjuster"
        );
        await _fixture.AddExposureSnapshotAsync(
            claim.Id,
            reserveAmount: 10.00000001m,
            paidAmount: 2.00000002m,
            recoveryAmount: 1.00000003m,
            currencyCode: "GBP",
            asOf: new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero)
        );
        await _fixture.AddExposureSnapshotAsync(
            claim.Id,
            reserveAmount: 123456789012345.12345678m,
            paidAmount: 21.12345678m,
            recoveryAmount: 0.00000001m,
            currencyCode: "GBP",
            asOf: new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero)
        );

        using var response = await _fixture.Client.GetAsync(
            $"/api/v1/claims?search={Uri.EscapeDataString(marker)}"
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = Assert.Single(body.RootElement.GetProperty("items").EnumerateArray());
        var exposure = item.GetProperty("exposure");
        Assert.Equal("GBP", exposure.GetProperty("currencyCode").GetString());
        Assert.Equal(
            123456789012345.12345678m,
            exposure.GetProperty("reserveAmount").GetDecimal()
        );
        Assert.Equal(21.12345678m, exposure.GetProperty("paidAmount").GetDecimal());
        Assert.Equal(0.00000001m, exposure.GetProperty("recoveryAmount").GetDecimal());
        Assert.Equal(
            new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero),
            exposure.GetProperty("asOf").GetDateTimeOffset()
        );
        Assert.False(exposure.TryGetProperty("outstandingAmount", out _));
        Assert.False(exposure.TryGetProperty("isStale", out _));
    }

    /// <summary>Publishes the canonical workbench summary operation and response schema.</summary>
    [PostgreSqlFact]
    public async Task OpenApiDocument_DescribesWorkbenchSummaryContract()
    {
        using var response = await _fixture.Client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var operation = document.RootElement
            .GetProperty("paths")
            .GetProperty("/api/v1/workbench/summary")
            .GetProperty("get");
        Assert.Equal("getWorkbenchSummary", operation.GetProperty("operationId").GetString());
        var summaryResponses = operation.GetProperty("responses");
        Assert.Equal(
            new[] { "200", "default" },
            summaryResponses.EnumerateObject().Select(item => item.Name).Order()
        );
        Assert.Equal(
            "#/components/responses/Problem",
            summaryResponses.GetProperty("default").GetProperty("$ref").GetString()
        );

        var schemaReference = operation
            .GetProperty("responses")
            .GetProperty("200")
            .GetProperty("content")
            .GetProperty("application/json")
            .GetProperty("schema")
            .GetProperty("$ref")
            .GetString()!;
        var schema = document.RootElement
            .GetProperty("components")
            .GetProperty("schemas")
            .GetProperty(schemaReference.Split('/').Last());
        var properties = schema.GetProperty("properties");
        Assert.Equal(
            new[] { "totalClaims", "countsByStatus", "exposure" }.Order(),
            properties.EnumerateObject().Select(property => property.Name).Order()
        );
        Assert.Equal(
            new[] { "totalClaims" },
            schema.GetProperty("required")
                .EnumerateArray()
                .Select(value => value.GetString()!)
        );
        Assert.Equal(0, properties.GetProperty("totalClaims").GetProperty("minimum").GetInt32());
        Assert.Equal(
            "integer",
            properties.GetProperty("countsByStatus")
                .GetProperty("additionalProperties")
                .GetProperty("type")
                .GetString()
        );
        Assert.Equal(
            0,
            properties.GetProperty("countsByStatus")
                .GetProperty("additionalProperties")
                .GetProperty("minimum")
                .GetInt32()
        );
    }

    /// <summary>Confirms the Development demo summary route is not mapped in Production.</summary>
    [PostgreSqlFact]
    public async Task WorkbenchSummary_IsUnavailableOutsideDevelopment()
    {
        using var productionFactory = _fixture.CreateProductionFactory();
        using var client = productionFactory.CreateClient();
        using var response = await client.GetAsync("/api/v1/workbench/summary");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
