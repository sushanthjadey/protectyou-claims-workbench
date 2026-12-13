using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Infrastructure.Persistence;

namespace ProtectYou.Claims.IntegrationTests;

/// <summary>PostgreSQL-backed API tests for claim status changes and audit history.</summary>
public sealed class ClaimLifecycleApiTests : IClassFixture<ClaimsQueryApiFixture>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ClaimsQueryApiFixture _fixture;

    /// <summary>Creates tests using the configured PostgreSQL test database.</summary>
    public ClaimLifecycleApiTests(ClaimsQueryApiFixture fixture) => _fixture = fixture;

    /// <summary>Updates a claim using its current ETag and persists the corresponding event.</summary>
    [PostgreSqlFact]
    public async Task UpdateStatus_ValidTransitionsUpdateClaimAndAuditHistory()
    {
        var marker = Guid.NewGuid().ToString("N");
        var claim = await _fixture.SeedClaimAsync(
            $"lifecycle-valid-{marker}",
            "GB",
            $"lifecycle-type-{marker}",
            "demo-adjuster"
        );
        var etag = await GetEtagAsync(claim.Id.Value);
        var transitions = new (string TargetStatus, string? Reason)[]
        {
            ("UnderReview", null),
            ("AwaitingInformation", "Missing invoice"),
            ("UnderReview", "Invoice received"),
            ("Approved", null),
            ("Settled", null),
            ("Closed", null),
        };

        ClaimDetailDto? detail = null;
        foreach (var (targetStatus, reason) in transitions)
        {
            using var response = await SendStatusUpdateAsync(
                claim.Id.Value,
                etag,
                CreateStatusBody(targetStatus, reason)
            );

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(response.Headers.ETag);
            etag = response.Headers.ETag!.ToString();
            detail = await response.Content.ReadFromJsonAsync<ClaimDetailDto>(JsonOptions);
        }

        Assert.NotNull(detail);
        Assert.Equal("Closed", detail.Status);
        Assert.Equal(7, detail.Version);
        Assert.Equal("\"7\"", etag);

        using var historyResponse = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{claim.Id.Value}/events"
        );
        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
        var events = await historyResponse.Content.ReadFromJsonAsync<List<ClaimEventDto>>(
            JsonOptions
        );
        var auditEvents = Assert.IsType<List<ClaimEventDto>>(events);
        Assert.Equal(transitions.Length, auditEvents.Count);
        Assert.Equal("StatusChanged", auditEvents[0].EventType);
        Assert.Equal("demo-adjuster", auditEvents[0].ActorDisplay);
        Assert.Contains("Reported to UnderReview", auditEvents[0].Summary, StringComparison.Ordinal);
        Assert.Contains("Missing invoice", auditEvents[1].Summary, StringComparison.Ordinal);
        Assert.Contains("Invoice received", auditEvents[2].Summary, StringComparison.Ordinal);
        Assert.Contains("Settled to Closed", auditEvents[^1].Summary, StringComparison.Ordinal);

        await using var db = CreateDbContext();
        var persistedEvents = await db.ClaimEvents
            .AsNoTracking()
            .Where(item => item.ClaimId == claim.Id)
            .OrderBy(item => item.OccurredAt)
            .ThenBy(item => item.EventId)
            .ToListAsync();
        Assert.Equal(transitions.Length, persistedEvents.Count);
        Assert.Equal(ClaimStatus.Reported, persistedEvents[0].PreviousStatus);
        Assert.Equal(ClaimStatus.UnderReview, persistedEvents[0].NewStatus);
        Assert.Equal(ClaimStatus.UnderReview, persistedEvents[1].PreviousStatus);
        Assert.Equal(ClaimStatus.AwaitingInformation, persistedEvents[1].NewStatus);
        Assert.Equal("demo-adjuster", persistedEvents[0].ActorId);
        Assert.All(
            persistedEvents,
            item =>
            {
                Assert.False(string.IsNullOrWhiteSpace(item.CorrelationId));
                Assert.Equal(TimeSpan.Zero, item.OccurredAt.Offset);
            }
        );
        Assert.Equal("Missing invoice", persistedEvents[1].Reason);
        Assert.Equal("Invoice received", persistedEvents[2].Reason);
    }

    /// <summary>Supports the approved UnderReview-to-Declined branch with its recorded reason.</summary>
    [PostgreSqlFact]
    public async Task UpdateStatus_DeclinedBranchRecordsDecisionReason()
    {
        var marker = Guid.NewGuid().ToString("N");
        var claim = await _fixture.SeedClaimAsync(
            $"lifecycle-declined-{marker}",
            "GB",
            $"lifecycle-type-{marker}",
            "demo-adjuster"
        );
        var etag = await GetEtagAsync(claim.Id.Value);

        using (var reviewResponse = await SendStatusUpdateAsync(
            claim.Id.Value,
            etag,
            CreateStatusBody("UnderReview", null)
        ))
        {
            Assert.Equal(HttpStatusCode.OK, reviewResponse.StatusCode);
            etag = reviewResponse.Headers.ETag!.ToString();
        }

        using var declineResponse = await SendStatusUpdateAsync(
            claim.Id.Value,
            etag,
            CreateStatusBody("Declined", "The reported loss is not covered.")
        );
        Assert.Equal(HttpStatusCode.OK, declineResponse.StatusCode);

        using var historyResponse = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{claim.Id.Value}/events"
        );
        var events = await historyResponse.Content.ReadFromJsonAsync<List<ClaimEventDto>>(
            JsonOptions
        );
        var auditEvents = Assert.IsType<List<ClaimEventDto>>(events);
        Assert.Equal(2, auditEvents.Count);
        Assert.Contains(
            "The reported loss is not covered.",
            auditEvents[^1].Summary,
            StringComparison.Ordinal
        );
    }

    /// <summary>Rejects an unapproved transition and leaves the aggregate and history unchanged.</summary>
    [PostgreSqlFact]
    public async Task UpdateStatus_InvalidTransitionReturnsConflictWithoutMutation()
    {
        var marker = Guid.NewGuid().ToString("N");
        var claim = await _fixture.SeedClaimAsync(
            $"lifecycle-invalid-{marker}",
            "GB",
            $"lifecycle-type-{marker}",
            "demo-adjuster"
        );
        var etag = await GetEtagAsync(claim.Id.Value);

        using var response = await SendStatusUpdateAsync(
            claim.Id.Value,
            etag,
            new { targetStatus = "Approved" }
        );

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var contentType = response.Content.Headers.ContentType;
        Assert.NotNull(contentType);
        Assert.Equal("application/problem+json", contentType.MediaType);

        using var detailResponse = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{claim.Id.Value}"
        );
        var detail = await detailResponse.Content.ReadFromJsonAsync<ClaimDetailDto>(JsonOptions);
        Assert.NotNull(detail);
        Assert.Equal("Reported", detail.Status);
        Assert.Equal(1, detail.Version);

        using var historyResponse = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{claim.Id.Value}/events"
        );
        var events = await historyResponse.Content.ReadFromJsonAsync<List<ClaimEventDto>>(
            JsonOptions
        );
        Assert.Empty(Assert.IsType<List<ClaimEventDto>>(events));
    }

    /// <summary>Returns not found for an unknown claim and does not disclose assignment scope.</summary>
    [PostgreSqlFact]
    public async Task UpdateStatus_MissingOrUnassignedClaimReturnsNotFound()
    {
        var missingId = Guid.NewGuid();
        using var missing = await SendStatusUpdateAsync(
            missingId,
            "\"0\"",
            new { targetStatus = "UnderReview" }
        );
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var marker = Guid.NewGuid().ToString("N");
        var unassigned = await _fixture.SeedClaimAsync(
            $"lifecycle-unassigned-{marker}",
            "GB",
            $"lifecycle-type-{marker}",
            "another-adjuster"
        );
        using var outsideScope = await SendStatusUpdateAsync(
            unassigned.Id.Value,
            "\"1\"",
            new { targetStatus = "UnderReview" }
        );
        Assert.Equal(HttpStatusCode.NotFound, outsideScope.StatusCode);

        using var missingHistory = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{missingId}/events"
        );
        Assert.Equal(HttpStatusCode.NotFound, missingHistory.StatusCode);

        using var outsideScopeHistory = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{unassigned.Id.Value}/events"
        );
        Assert.Equal(HttpStatusCode.NotFound, outsideScopeHistory.StatusCode);
    }

    /// <summary>Allows only one concurrent request to commit against a given aggregate version.</summary>
    [PostgreSqlFact]
    public async Task UpdateStatus_ConcurrentRequestsOnlyOneCanCommit()
    {
        var marker = Guid.NewGuid().ToString("N");
        var claim = await _fixture.SeedClaimAsync(
            $"lifecycle-concurrent-{marker}",
            "GB",
            $"lifecycle-type-{marker}",
            "demo-adjuster"
        );
        var etag = await GetEtagAsync(claim.Id.Value);
        using var firstRequest = CreateStatusUpdateRequest(
            claim.Id.Value,
            etag,
            new { targetStatus = "UnderReview" }
        );
        using var secondRequest = CreateStatusUpdateRequest(
            claim.Id.Value,
            etag,
            new { targetStatus = "UnderReview" }
        );

        var responses = await Task.WhenAll(
            _fixture.Client.SendAsync(firstRequest),
            _fixture.Client.SendAsync(secondRequest)
        );
        try
        {
            Assert.Equal(
                1,
                responses.Count(response => response.StatusCode == HttpStatusCode.OK)
            );
            Assert.Equal(
                1,
                responses.Count(response =>
                    response.StatusCode == HttpStatusCode.PreconditionFailed
                )
            );
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }

        using var historyResponse = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{claim.Id.Value}/events"
        );
        var events = await historyResponse.Content.ReadFromJsonAsync<List<ClaimEventDto>>(
            JsonOptions
        );
        Assert.Single(Assert.IsType<List<ClaimEventDto>>(events));

        using var detailResponse = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{claim.Id.Value}"
        );
        var detail = await detailResponse.Content.ReadFromJsonAsync<ClaimDetailDto>(JsonOptions);
        Assert.NotNull(detail);
        Assert.Equal("UnderReview", detail.Status);
        Assert.Equal(2, detail.Version);
    }

    /// <summary>Rolls back the claim version when inserting its audit event fails.</summary>
    [PostgreSqlFact]
    public async Task UpdateStatus_FailedEventPersistenceRollsBackClaimStatus()
    {
        var marker = Guid.NewGuid().ToString("N");
        var claim = await _fixture.SeedClaimAsync(
            $"lifecycle-failure-{marker}",
            "GB",
            $"lifecycle-type-{marker}",
            "demo-adjuster"
        );
        var functionName = $"reject_claim_event_{Guid.NewGuid():N}";
        var triggerName = $"reject_claim_event_trigger_{Guid.NewGuid():N}";
        var quotedFunctionName = QuoteIdentifier(functionName);
        var quotedTriggerName = QuoteIdentifier(triggerName);
        await using var db = CreateDbContext();

        // PostgreSQL DDL cannot parameterize identifiers; interpolations are quoted generated names and a Guid.
#pragma warning disable EF1002
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                $"""
                CREATE FUNCTION claims.{quotedFunctionName}() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    IF NEW.claim_id = '{claim.Id.Value:D}'::uuid THEN
                        RAISE EXCEPTION 'Injected claim-event persistence failure';
                    END IF;
                    RETURN NEW;
                END;
                $$;
                """
            );
            await db.Database.ExecuteSqlRawAsync(
                $"""
                CREATE TRIGGER {quotedTriggerName}
                BEFORE INSERT ON claims.claim_events
                FOR EACH ROW EXECUTE FUNCTION claims.{quotedFunctionName}();
                """
            );

            var etag = await GetEtagAsync(claim.Id.Value);
            using var response = await SendStatusUpdateAsync(
                claim.Id.Value,
                etag,
                new { targetStatus = "UnderReview" }
            );
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync(
                $"DROP TRIGGER IF EXISTS {quotedTriggerName} ON claims.claim_events;"
            );
            await db.Database.ExecuteSqlRawAsync(
                $"DROP FUNCTION IF EXISTS claims.{quotedFunctionName}();"
            );
        }
#pragma warning restore EF1002

        var persistedClaim = await db.Claims
            .AsNoTracking()
            .SingleAsync(item => item.Id == claim.Id);
        Assert.Equal(ClaimStatus.Reported, persistedClaim.Status);
        Assert.Equal(1, persistedClaim.Version);
        Assert.False(await db.ClaimEvents.AnyAsync(item => item.ClaimId == claim.Id));
    }

    /// <summary>Rejects a missing or malformed If-Match header and invalid request fields.</summary>
    [PostgreSqlFact]
    public async Task UpdateStatus_InvalidRequestReturnsProblemDetails()
    {
        var marker = Guid.NewGuid().ToString("N");
        var claim = await _fixture.SeedClaimAsync(
            $"lifecycle-input-{marker}",
            "GB",
            $"lifecycle-type-{marker}",
            "demo-adjuster"
        );

        using var missingEtag = await SendStatusUpdateAsync(
            claim.Id.Value,
            null,
            new { targetStatus = "UnderReview" }
        );
        Assert.Equal(HttpStatusCode.BadRequest, missingEtag.StatusCode);

        using var invalidEtag = await SendStatusUpdateAsync(
            claim.Id.Value,
            "W/\"1\"",
            new { targetStatus = "UnderReview" }
        );
        Assert.Equal(HttpStatusCode.BadRequest, invalidEtag.StatusCode);

        using var nonCanonicalEtag = await SendStatusUpdateAsync(
            claim.Id.Value,
            "\"01\"",
            new { targetStatus = "UnderReview" }
        );
        Assert.Equal(HttpStatusCode.BadRequest, nonCanonicalEtag.StatusCode);

        using var invalidStatus = await SendStatusUpdateAsync(
            claim.Id.Value,
            "\"1\"",
            new { targetStatus = "Withdrawn" }
        );
        Assert.Equal(HttpStatusCode.BadRequest, invalidStatus.StatusCode);

        using var invalidReason = await SendStatusUpdateAsync(
            claim.Id.Value,
            "\"1\"",
            new { targetStatus = "UnderReview", reason = new string('x', 1001) }
        );
        Assert.Equal(HttpStatusCode.BadRequest, invalidReason.StatusCode);
    }

    /// <summary>Documents the lifecycle operations and their canonical response schemas.</summary>
    [PostgreSqlFact]
    public async Task OpenApi_DescribesCanonicalStatusAndEventOperations()
    {
        using var response = await _fixture.Client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = document.RootElement.GetProperty("paths");
        var status = paths
            .GetProperty("/api/v1/claims/{claimId}/status")
            .GetProperty("patch");
        Assert.Equal("updateClaimStatus", status.GetProperty("operationId").GetString());
        Assert.Equal(
            new[] { "200", "409", "412", "default" },
            status.GetProperty("responses")
                .EnumerateObject()
                .Select(item => item.Name)
                .Order()
                .ToArray()
        );
        var ifMatch = status.GetProperty("parameters")
            .EnumerateArray()
            .Single(parameter => parameter.GetProperty("name").GetString() == "If-Match");
        Assert.Equal("header", ifMatch.GetProperty("in").GetString());
        Assert.True(ifMatch.GetProperty("required").GetBoolean());

        var events = paths
            .GetProperty("/api/v1/claims/{claimId}/events")
            .GetProperty("get");
        Assert.Equal("listClaimEvents", events.GetProperty("operationId").GetString());
        Assert.Equal(
            new[] { "200", "default" },
            events.GetProperty("responses")
                .EnumerateObject()
                .Select(item => item.Name)
                .Order()
                .ToArray()
        );
    }

    private static ClaimsDbContext CreateDbContext()
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "ConnectionStrings__ClaimsDatabase"
        );
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set ConnectionStrings__ClaimsDatabase to a dedicated PostgreSQL test database."
            );
        }

        return new ClaimsDbContext(
            new DbContextOptionsBuilder<ClaimsDbContext>().UseNpgsql(connectionString).Options
        );
    }

    private static string QuoteIdentifier(string identifier) =>
        $"\"{identifier.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";

    private static object CreateStatusBody(string targetStatus, string? reason)
    {
        var body = new Dictionary<string, object?> { ["targetStatus"] = targetStatus };
        if (reason is not null)
        {
            body["reason"] = reason;
        }

        return body;
    }

    private async Task<string> GetEtagAsync(Guid claimId)
    {
        using var response = await _fixture.Client.GetAsync($"/api/v1/claims/{claimId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(response.Headers.ETag);
        return response.Headers.ETag!.ToString();
    }

    private async Task<HttpResponseMessage> SendStatusUpdateAsync(
        Guid claimId,
        string? etag,
        object body
    )
    {
        using var request = CreateStatusUpdateRequest(claimId, etag, body);
        return await _fixture.Client.SendAsync(request);
    }

    private static HttpRequestMessage CreateStatusUpdateRequest(
        Guid claimId,
        string? etag,
        object body
    )
    {
        var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/v1/claims/{claimId}/status"
        )
        {
            Content = JsonContent.Create(body),
        };

        if (etag is not null)
        {
            request.Headers.TryAddWithoutValidation("If-Match", etag);
        }

        return request;
    }

    private sealed record ClaimDetailDto(string Status, int Version);

    private sealed record ClaimEventDto(
        Guid EventId,
        string EventType,
        DateTimeOffset OccurredAt,
        string ActorDisplay,
        string Summary
    );
}
