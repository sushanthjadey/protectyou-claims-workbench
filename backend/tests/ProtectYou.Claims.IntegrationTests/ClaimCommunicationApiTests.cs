using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ProtectYou.Claims.Api.Claims;

namespace ProtectYou.Claims.IntegrationTests;

/// <summary>PostgreSQL-backed tests for recording and retrieving partner repairer interactions.</summary>
public sealed class ClaimCommunicationApiTests : IClassFixture<ClaimsQueryApiFixture>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ClaimsQueryApiFixture _fixture;

    /// <summary>Creates tests using the configured PostgreSQL test database.</summary>
    public ClaimCommunicationApiTests(ClaimsQueryApiFixture fixture) => _fixture = fixture;

    /// <summary>Verifies generated route metadata and payload shapes match canonical OpenAPI.</summary>
    [PostgreSqlFact]
    public async Task Communications_OpenApi_ExposesCanonicalOperationsAndSchemas()
    {
        using var response = await _fixture.Client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        var path = root.GetProperty("paths").GetProperty("/api/v1/claims/{claimId}/communications");
        var get = path.GetProperty("get");
        var post = path.GetProperty("post");
        Assert.Equal("listClaimCommunications", get.GetProperty("operationId").GetString());
        Assert.Equal("createClaimCommunication", post.GetProperty("operationId").GetString());
        Assert.True(get.GetProperty("responses").TryGetProperty("200", out _));
        Assert.True(post.GetProperty("responses").TryGetProperty("201", out _));
        Assert.Equal(
            "Problem",
            post.GetProperty("responses")
                .GetProperty("default")
                .GetProperty("$ref")
                .GetString()
                ?.Split('/')[^1]
        );

        var schemas = root.GetProperty("components").GetProperty("schemas");
        var idempotencyKey = post.GetProperty("parameters")
            .EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == "Idempotency-Key");
        Assert.Equal(100, idempotencyKey.GetProperty("schema").GetProperty("maxLength").GetInt32());

        var listSchema = get.GetProperty("responses")
            .GetProperty("200")
            .GetProperty("content")
            .GetProperty("application/json")
            .GetProperty("schema");
        Assert.Equal("array", listSchema.GetProperty("type").GetString());
        var listItem = ResolveSchema(schemas, listSchema.GetProperty("items"));
        var listRequired = listItem
            .GetProperty("required")
            .EnumerateArray()
            .Select(item => item.GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        Assert.Subset(
            new HashSet<string>(
                ["communicationId", "recordedAt", "channel", "direction", "summary"],
                StringComparer.Ordinal
            ),
            listRequired
        );

        var requestSchema = ResolveSchema(
            schemas,
            post.GetProperty("requestBody")
                .GetProperty("content")
                .GetProperty("application/json")
                .GetProperty("schema")
        );
        var requestRequired = requestSchema
            .GetProperty("required")
            .EnumerateArray()
            .Select(item => item.GetString())
            .ToHashSet(StringComparer.Ordinal);
        Assert.Subset(
            new HashSet<string>(["channel", "direction", "summary"], StringComparer.Ordinal),
            requestRequired!
        );
        Assert.Equal(
            200,
            requestSchema
                .GetProperty("properties")
                .GetProperty("subject")
                .GetProperty("maxLength")
                .GetInt32()
        );
        Assert.Equal(
            5000,
            requestSchema
                .GetProperty("properties")
                .GetProperty("summary")
                .GetProperty("maxLength")
                .GetInt32()
        );
        Assert.Equal(
            new[]
            {
                "channel",
                "direction",
                "occurredAt",
                "repairerReference",
                "subject",
                "summary",
            },
            requestSchema
                .GetProperty("properties")
                .EnumerateObject()
                .Select(item => item.Name)
                .Order(StringComparer.Ordinal)
                .ToArray()
        );

        var createdSchema = ResolveSchema(
            schemas,
            post.GetProperty("responses")
                .GetProperty("201")
                .GetProperty("content")
                .GetProperty("application/json")
                .GetProperty("schema")
        );
        var createdRequired = createdSchema
            .GetProperty("required")
            .EnumerateArray()
            .Select(item => item.GetString())
            .ToHashSet(StringComparer.Ordinal);
        Assert.Subset(
            new HashSet<string>(
                ["communicationId", "recordedAt", "channel", "direction", "summary"],
                StringComparer.Ordinal
            ),
            createdRequired!
        );
        Assert.Equal(
            new[]
            {
                "channel",
                "communicationId",
                "deliveryStatus",
                "direction",
                "occurredAt",
                "recordedAt",
                "recordedBy",
                "repairerReference",
                "subject",
                "summary",
            },
            createdSchema
                .GetProperty("properties")
                .EnumerateObject()
                .Select(item => item.Name)
                .Order(StringComparer.Ordinal)
                .ToArray()
        );
    }

    /// <summary>Creates a communication and returns the persisted chronological claim history.</summary>
    [PostgreSqlFact]
    public async Task Communications_CreateAndList_ReturnsClaimScopedChronologicalHistory()
    {
        var claim = await _fixture.SeedClaimAsync(
            $"communication-{Guid.NewGuid():N}",
            "GB",
            "communication-test",
            "demo-adjuster"
        );
        var earlier = DateTimeOffset.FromUnixTimeSeconds(
            DateTimeOffset.UtcNow.AddHours(-3).ToUnixTimeSeconds()
        );
        var later = earlier.AddMinutes(30);

        using var createdLater = await _fixture.Client.PostAsJsonAsync(
            $"/api/v1/claims/{claim.Id.Value}/communications",
            new CreateCommunicationBody(
                "partner-77",
                "phone",
                "outbound",
                "Inspection",
                "Agreed an inspection time.",
                later
            ),
            JsonOptions
        );
        Assert.Equal(HttpStatusCode.Created, createdLater.StatusCode);
        using var laterJson = JsonDocument.Parse(await createdLater.Content.ReadAsStringAsync());
        Assert.Equal(
            "partner-77",
            laterJson.RootElement.GetProperty("repairerReference").GetString()
        );
        Assert.Equal("demo-adjuster", laterJson.RootElement.GetProperty("recordedBy").GetString());
        Assert.False(laterJson.RootElement.TryGetProperty("deliveryStatus", out _));
        var recordedAt = laterJson.RootElement.GetProperty("recordedAt").GetDateTimeOffset();
        Assert.Equal(TimeSpan.Zero, recordedAt.Offset);

        using var createdEarlier = await _fixture.Client.PostAsJsonAsync(
            $"/api/v1/claims/{claim.Id.Value}/communications",
            new CreateCommunicationBody(
                null,
                "portal",
                "inbound",
                null,
                "Repairer uploaded an estimate.",
                earlier
            ),
            JsonOptions
        );
        Assert.Equal(HttpStatusCode.Created, createdEarlier.StatusCode);
        using var earlierJson = JsonDocument.Parse(
            await createdEarlier.Content.ReadAsStringAsync()
        );
        Assert.False(earlierJson.RootElement.TryGetProperty("repairerReference", out _));
        Assert.False(earlierJson.RootElement.TryGetProperty("subject", out _));

        var beforeDefaultTimestamp = DateTimeOffset.UtcNow;
        using var createdWithoutOccurrence = await _fixture.Client.PostAsJsonAsync(
            $"/api/v1/claims/{claim.Id.Value}/communications",
            new CreateCommunicationBody(
                null,
                "phone",
                "inbound",
                null,
                "Follow-up recorded.",
                null
            ),
            JsonOptions
        );
        var afterDefaultTimestamp = DateTimeOffset.UtcNow;
        Assert.Equal(HttpStatusCode.Created, createdWithoutOccurrence.StatusCode);
        using var defaultTimestampJson = JsonDocument.Parse(
            await createdWithoutOccurrence.Content.ReadAsStringAsync()
        );
        var defaultOccurredAt = defaultTimestampJson
            .RootElement.GetProperty("occurredAt")
            .GetDateTimeOffset();
        Assert.InRange(defaultOccurredAt, beforeDefaultTimestamp, afterDefaultTimestamp);

        using var historyResponse = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{claim.Id.Value}/communications"
        );
        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
        var history = await historyResponse.Content.ReadFromJsonAsync<List<CommunicationDto>>(
            JsonOptions
        );
        var records = Assert.IsType<List<CommunicationDto>>(history);
        Assert.Equal(3, records.Count);
        Assert.Equal(earlier, records[0].OccurredAt);
        Assert.Equal("Repairer uploaded an estimate.", records[0].Summary);
        Assert.Equal(later, records[1].OccurredAt);

        var persistedState = await _fixture.GetCommunicationStateAsync(claim.Id);
        Assert.Equal(4, persistedState.Version);
        Assert.Equal(3, persistedState.CommunicationCount);
    }

    /// <summary>Rejects invalid required fields and schema length violations using Problem Details.</summary>
    [PostgreSqlFact]
    public async Task Communications_InvalidRequests_ReturnConsistentValidationProblems()
    {
        var claim = await _fixture.SeedClaimAsync(
            $"communication-invalid-{Guid.NewGuid():N}",
            "GB",
            "communication-test",
            "demo-adjuster"
        );
        var uri = $"/api/v1/claims/{claim.Id.Value}/communications";
        using var response = await _fixture.Client.PostAsJsonAsync(
            uri,
            new CreateCommunicationBody("partner", "phone", "sideways", null, "", null),
            JsonOptions
        );
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith(
            "application/problem+json",
            response.Content.Headers.ContentType?.ToString(),
            StringComparison.OrdinalIgnoreCase
        );
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(400, problem.RootElement.GetProperty("status").GetInt32());
        Assert.True(problem.RootElement.TryGetProperty("traceId", out _));
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("direction", out _));

        using var longSummary = await _fixture.Client.PostAsJsonAsync(
            uri,
            new CreateCommunicationBody(
                null,
                "phone",
                "inbound",
                new string('x', 201),
                new string('x', 5001),
                null
            ),
            JsonOptions
        );
        Assert.Equal(HttpStatusCode.BadRequest, longSummary.StatusCode);

        using var invalidKeyRequest = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = JsonContent.Create(
                new CreateCommunicationBody(null, "phone", "inbound", null, "Summary", null),
                options: JsonOptions
            ),
        };
        invalidKeyRequest.Headers.TryAddWithoutValidation("Idempotency-Key", new string('k', 101));
        using var invalidKey = await _fixture.Client.SendAsync(invalidKeyRequest);
        Assert.Equal(HttpStatusCode.BadRequest, invalidKey.StatusCode);
    }

    /// <summary>Caps request size for communication creation to constrain oversized text payloads.</summary>
    [Fact]
    public void Communications_Create_DeclaresRequestSizeLimit()
    {
        var method = typeof(ClaimCommunicationsController).GetMethod(
            nameof(ClaimCommunicationsController.Create)
        );
        var limit = Assert.Single(
            method!.GetCustomAttributes(
                typeof(Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute),
                false
            )
        );
        Assert.Equal(
            64 * 1024,
            ((Microsoft.AspNetCore.Http.Metadata.IRequestSizeLimitMetadata)limit).MaxRequestBodySize
        );
    }

    /// <summary>Returns not found for absent and differently assigned claims on both operations.</summary>
    [PostgreSqlFact]
    public async Task Communications_MissingOrUnassignedClaims_AreNotExposed()
    {
        var other = await _fixture.SeedClaimAsync(
            $"communication-other-{Guid.NewGuid():N}",
            "GB",
            "communication-test",
            "another-adjuster"
        );
        var missingId = Guid.NewGuid();
        using var getOther = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{other.Id.Value}/communications"
        );
        using var postOther = await _fixture.Client.PostAsJsonAsync(
            $"/api/v1/claims/{other.Id.Value}/communications",
            new CreateCommunicationBody(null, "phone", "inbound", null, "A summary", null),
            JsonOptions
        );
        using var getMissing = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{missingId}/communications"
        );
        using var postMissing = await _fixture.Client.PostAsJsonAsync(
            $"/api/v1/claims/{missingId}/communications",
            new CreateCommunicationBody(null, "phone", "inbound", null, "A summary", null),
            JsonOptions
        );
        Assert.Equal(HttpStatusCode.NotFound, getOther.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, postOther.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getMissing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, postMissing.StatusCode);
    }

    /// <summary>Ensures unauthenticated demo communication operations stay disabled in Production.</summary>
    [PostgreSqlFact]
    public async Task Communications_AreUnavailableOutsideDevelopment()
    {
        using var productionFactory = _fixture.CreateProductionFactory();
        using var client = productionFactory.CreateClient();
        var claimId = Guid.NewGuid();
        using var get = await client.GetAsync($"/api/v1/claims/{claimId}/communications");
        using var post = await client.PostAsJsonAsync(
            $"/api/v1/claims/{claimId}/communications",
            new CreateCommunicationBody(null, "phone", "inbound", null, "A summary", null),
            JsonOptions
        );

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);
    }

    private sealed record CreateCommunicationBody(
        string? RepairerReference,
        string Channel,
        string Direction,
        string? Subject,
        string Summary,
        DateTimeOffset? OccurredAt
    );

    private sealed record CommunicationDto(
        Guid CommunicationId,
        string? RepairerReference,
        string Channel,
        string Direction,
        string? Subject,
        string Summary,
        DateTimeOffset OccurredAt,
        DateTimeOffset RecordedAt,
        string RecordedBy
    );

    private static JsonElement ResolveSchema(JsonElement schemas, JsonElement schema)
    {
        if (!schema.TryGetProperty("$ref", out var reference))
        {
            return schema;
        }

        var componentName = reference.GetString()?.Split('/')[^1];
        Assert.False(string.IsNullOrWhiteSpace(componentName));
        return schemas.GetProperty(componentName!);
    }
}
