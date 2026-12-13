using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ProtectYou.Claims.IntegrationTests;

/// <summary>Verifies the API host's scaffold endpoints.</summary>
public sealed class ApiScaffoldTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    /// <summary>Creates an HTTP client for the API host.</summary>
    public ApiScaffoldTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    /// <summary>Confirms that the process health endpoint is available.</summary>
    [Fact]
    public async Task HealthEndpoint_ReturnsHealthy()
    {
        using var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    /// <summary>Confirms that the OpenAPI document is served.</summary>
    [Fact]
    public async Task OpenApiDocument_IsServed()
    {
        using var response = await _client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("openapi", await response.Content.ReadAsStringAsync());
    }

    /// <summary>Confirms that Swagger UI is served.</summary>
    [Fact]
    public async Task SwaggerUi_IsServed()
    {
        using var response = await _client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "swagger",
            await response.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase
        );
    }

    /// <summary>Confirms that unmatched routes return a correlated Problem Details response.</summary>
    [Fact]
    public async Task UnmatchedRoute_ReturnsProblemDetailsWithTraceId()
    {
        using var response = await _client.GetAsync("/unmatched-route");
        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("\"traceId\"", responseBody, StringComparison.Ordinal);
    }
}
