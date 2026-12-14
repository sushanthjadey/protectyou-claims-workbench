using System.Net;
using System.Text.Json;

namespace ProtectYou.Claims.IntegrationTests;

/// <summary>PostgreSQL-backed API tests for market reference values.</summary>
public sealed class MarketsApiTests : IClassFixture<ClaimsQueryApiFixture>
{
    private readonly ClaimsQueryApiFixture _fixture;

    /// <summary>Creates tests using the configured PostgreSQL test database.</summary>
    public MarketsApiTests(ClaimsQueryApiFixture fixture) => _fixture = fixture;

    /// <summary>Returns distinct assigned market codes without invented metadata.</summary>
    [PostgreSqlFact]
    public async Task GetMarkets_ReturnsDistinctAssignedCodesAsDisplayNames()
    {
        var marker = Guid.NewGuid().ToString("N")[..8];
        var firstMarket = $"A{marker}";
        var secondMarket = $"B{marker}";
        var otherAdjusterMarket = $"C{marker}";

        await _fixture.SeedClaimAsync(
            $"market-first-{marker}",
            firstMarket,
            "markets-api-test",
            "demo-adjuster"
        );
        await _fixture.SeedClaimAsync(
            $"market-duplicate-{marker}",
            firstMarket,
            "markets-api-test",
            "demo-adjuster"
        );
        await _fixture.SeedClaimAsync(
            $"market-second-{marker}",
            secondMarket,
            "markets-api-test",
            "demo-adjuster"
        );
        await _fixture.SeedClaimAsync(
            $"market-other-adjuster-{marker}",
            otherAdjusterMarket,
            "markets-api-test",
            "other-adjuster"
        );

        using var response = await _fixture.Client.GetAsync("/api/v1/markets");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var markets = document.RootElement.EnumerateArray().ToArray();
        var returnedCodes = markets
            .Select(market => market.GetProperty("code").GetString())
            .ToArray();

        Assert.Equal(1, returnedCodes.Count(code => code == firstMarket));
        Assert.Contains(secondMarket, returnedCodes);
        Assert.DoesNotContain(otherAdjusterMarket, returnedCodes);

        foreach (
            var market in markets.Where(item =>
                item.GetProperty("code").GetString() == firstMarket
                || item.GetProperty("code").GetString() == secondMarket
            )
        )
        {
            var code = market.GetProperty("code").GetString();
            Assert.Equal(code, market.GetProperty("displayName").GetString());
            Assert.False(market.TryGetProperty("currencyCode", out _));
            Assert.False(market.TryGetProperty("locale", out _));
        }
    }

    /// <summary>Returns no market reference values for an adjuster without assigned claims.</summary>
    [PostgreSqlFact]
    public async Task MarketsQuery_ReturnsEmptyForAnAdjusterWithoutAssignedClaims()
    {
        var markets = await _fixture.GetMarketsAsync($"market-empty-{Guid.NewGuid():N}");

        Assert.Empty(markets);
    }

    /// <summary>Does not expose the demo market route outside Development.</summary>
    [PostgreSqlFact]
    public async Task GetMarkets_IsUnavailableOutsideDevelopment()
    {
        using var factory = _fixture.CreateProductionFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/markets");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>Describes the market operation and its canonical Problem Details response.</summary>
    [PostgreSqlFact]
    public async Task OpenApiDocument_DescribesMarketsOperation()
    {
        using var response = await _fixture.Client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var operation = document
            .RootElement.GetProperty("paths")
            .GetProperty("/api/v1/markets")
            .GetProperty("get");
        var responses = operation.GetProperty("responses");

        Assert.Equal("listMarkets", operation.GetProperty("operationId").GetString());
        Assert.Equal(
            "#/components/responses/Problem",
            responses.GetProperty("default").GetProperty("$ref").GetString()
        );
        Assert.False(responses.TryGetProperty("404", out _));
    }
}
