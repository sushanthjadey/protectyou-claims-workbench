using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProtectYou.Claims.Application.Claims.Queries;
using ProtectYou.Claims.Application.Documents;
using ProtectYou.Claims.Application.Markets;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.ValueObjects;
using ProtectYou.Claims.Infrastructure.Documents;
using ProtectYou.Claims.Infrastructure.Persistence;

namespace ProtectYou.Claims.IntegrationTests;

/// <summary>PostgreSQL-backed HTTP tests for the approved claims query operations.</summary>
public sealed class ClaimsQueryApiTests : IClassFixture<ClaimsQueryApiFixture>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ClaimsQueryApiFixture _fixture;

    /// <summary>Creates tests using the configured PostgreSQL test database.</summary>
    public ClaimsQueryApiTests(ClaimsQueryApiFixture fixture) => _fixture = fixture;

    /// <summary>Rejects path-like keys and removes partial writes from private storage.</summary>
    [Fact]
    public async Task LocalDocumentStorage_RejectsTraversalAndCleansPartialWrites()
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            "protectyou-storage-security",
            Guid.NewGuid().ToString("N")
        );
        var storage = new LocalPrivateDocumentStorage(
            Microsoft.Extensions.Options.Options.Create(
                new DocumentStorageOptions { RootPath = root }
            )
        );
        await Assert.ThrowsAsync<System.Security.SecurityException>(async () =>
            await storage.OpenReadAsync("..\\outside", CancellationToken.None)
        );

        await using var stream = new FailingReadStream();
        await Assert.ThrowsAsync<IOException>(async () =>
            await storage.WriteAsync(stream, CancellationToken.None)
        );
        Assert.Empty(Directory.EnumerateFiles(root));
        Directory.Delete(root, recursive: true);
    }

    /// <summary>Uploads, lists and downloads a valid signed document with safe response headers.</summary>
    [PostgreSqlFact]
    public async Task ClaimDocuments_UploadListAndDownloadUsePrivateAuthorizedContent()
    {
        var claim = await _fixture.SeedClaimAsync(
            $"document-{Guid.NewGuid():N}",
            "GB",
            "document-test",
            "demo-adjuster"
        );
        using var content = new MultipartFormDataContent();
        var bytes = "%PDF-1.7\nsynthetic"u8.ToArray();
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
            "text/html"
        );
        content.Add(fileContent, "file", "..\\..\\evidence.pdf");
        content.Add(new StringContent("Synthetic evidence"), "description");

        using var upload = await _fixture.Client.PostAsync(
            $"/api/v1/claims/{claim.Id.Value}/documents",
            content
        );

        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        using var uploadedJson = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var documentId = uploadedJson.RootElement.GetProperty("documentId").GetGuid();
        Assert.Equal("evidence.pdf", uploadedJson.RootElement.GetProperty("fileName").GetString());
        Assert.Equal(
            "application/pdf",
            uploadedJson.RootElement.GetProperty("mediaType").GetString()
        );
        Assert.Equal(
            "Synthetic evidence",
            uploadedJson.RootElement.GetProperty("description").GetString()
        );
        Assert.Equal(
            "demo-adjuster",
            uploadedJson.RootElement.GetProperty("uploadedBy").GetString()
        );

        using var list = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{claim.Id.Value}/documents"
        );
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        using var listJson = JsonDocument.Parse(await list.Content.ReadAsStringAsync());
        Assert.Equal(documentId, listJson.RootElement[0].GetProperty("documentId").GetGuid());

        using var download = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{claim.Id.Value}/documents/{documentId}"
        );
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("application/octet-stream", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", download.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal(bytes, await download.Content.ReadAsByteArrayAsync());
    }

    /// <summary>Rejects unsupported file extensions and MIME-spoofed bytes.</summary>
    [PostgreSqlFact]
    public async Task ClaimDocuments_RejectsUnsupportedAndSpoofedFiles()
    {
        var claim = await _fixture.SeedClaimAsync(
            $"document-invalid-{Guid.NewGuid():N}",
            "GB",
            "document-test",
            "demo-adjuster"
        );
        foreach (
            var (name, bytes) in new[]
            {
                ("payload.exe", new byte[] { 0x4d, 0x5a, 0x90 }),
                ("payload.pdf", "<html>not pdf</html>"u8.ToArray()),
            }
        )
        {
            using var content = new MultipartFormDataContent();
            content.Add(new ByteArrayContent(bytes), "file", name);
            using var response = await _fixture.Client.PostAsync(
                $"/api/v1/claims/{claim.Id.Value}/documents",
                content
            );
            Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        }
    }

    /// <summary>Rejects documents above the approved maximum size.</summary>
    [PostgreSqlFact]
    public async Task ClaimDocuments_RejectsFilesLargerThanTenMiB()
    {
        var claim = await _fixture.SeedClaimAsync(
            $"document-large-{Guid.NewGuid():N}",
            "GB",
            "document-test",
            "demo-adjuster"
        );
        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent(new byte[10 * 1024 * 1024 + 1]), "file", "large.pdf");

        using var response = await _fixture.Client.PostAsync(
            $"/api/v1/claims/{claim.Id.Value}/documents",
            content
        );

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    /// <summary>Returns not found for another adjuster's claim and mismatched claim/document IDs.</summary>
    [PostgreSqlFact]
    public async Task ClaimDocuments_HidesUnassignedClaimsAndCrossClaimDocuments()
    {
        var own = await _fixture.SeedClaimAsync(
            $"document-own-{Guid.NewGuid():N}",
            "GB",
            "document-test",
            "demo-adjuster"
        );
        var other = await _fixture.SeedClaimAsync(
            $"document-other-{Guid.NewGuid():N}",
            "GB",
            "document-test",
            "other-adjuster"
        );
        using var ownList = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{own.Id.Value}/documents"
        );
        using var otherList = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{other.Id.Value}/documents"
        );
        Assert.Equal(HttpStatusCode.OK, ownList.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherList.StatusCode);
        using var missingClaimList = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{Guid.NewGuid()}/documents"
        );
        Assert.Equal(HttpStatusCode.NotFound, missingClaimList.StatusCode);

        using var ownContent = new MultipartFormDataContent();
        ownContent.Add(new ByteArrayContent("%PDF-1.7\nbody"u8.ToArray()), "file", "own.pdf");
        using var upload = await _fixture.Client.PostAsync(
            $"/api/v1/claims/{own.Id.Value}/documents",
            ownContent
        );
        using var uploadedJson = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var documentId = uploadedJson.RootElement.GetProperty("documentId").GetGuid();
        using var crossClaimDownload = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{other.Id.Value}/documents/{documentId}"
        );
        Assert.Equal(HttpStatusCode.NotFound, crossClaimDownload.StatusCode);
        using var missingDocumentDownload = await _fixture.Client.GetAsync(
            $"/api/v1/claims/{own.Id.Value}/documents/{Guid.NewGuid()}"
        );
        Assert.Equal(HttpStatusCode.NotFound, missingDocumentDownload.StatusCode);
    }

    /// <summary>Compensates private storage when metadata persistence fails.</summary>
    [PostgreSqlFact]
    public async Task ClaimDocuments_DatabaseFailureDeletesStoredObjectAndDoesNotAddMetadata()
    {
        var claim = await _fixture.SeedClaimAsync(
            $"document-compensation-{Guid.NewGuid():N}",
            "GB",
            "document-test",
            "demo-adjuster"
        );
        var duplicateStorageKey = $"existing-opaque-{Guid.NewGuid():N}";
        await _fixture.SeedDocumentAsync(claim.Id, duplicateStorageKey);
        var storage = new DuplicateKeyStorage(duplicateStorageKey);
        using var factory = _fixture.CreateFactoryWithStorage(storage);
        using var client = factory.CreateClient();
        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent("%PDF-1.7\nbody"u8.ToArray()), "file", "failed.pdf");

        using var response = await client.PostAsync(
            $"/api/v1/claims/{claim.Id.Value}/documents",
            content
        );

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(duplicateStorageKey, storage.DeletedKey);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("failed.pdf", problem, StringComparison.Ordinal);
        Assert.DoesNotContain(duplicateStorageKey, problem, StringComparison.Ordinal);
        var documents = await _fixture.GetDocumentsAsync(claim.Id);
        Assert.Single(documents);
    }

    /// <summary>Returns an assigned claim and excludes records outside the demo adjuster's scope.</summary>
    [PostgreSqlFact]
    public async Task ListClaims_ReturnsOnlyAssignedClaimsWithContractEnvelope()
    {
        var marker = Guid.NewGuid().ToString("N");
        var own = await _fixture.SeedClaimAsync(
            $"list-{marker}",
            "GB",
            "list-type",
            "demo-adjuster"
        );
        await _fixture.SeedClaimAsync($"other-{marker}", "GB", "list-type", "other-adjuster");

        using var response = await _fixture.Client.GetAsync(
            $"/api/v1/claims?search={marker}&page=1&pageSize=10&sort=claimReference&direction=asc"
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedClaimsDto>(JsonOptions);
        Assert.NotNull(page);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(own.Id.Value, Assert.Single(page.Items).ClaimId);
        Assert.Equal(1, page.Page);
        Assert.Equal(10, page.PageSize);
    }

    /// <summary>Applies the OpenAPI defaults when paging and sorting parameters are omitted.</summary>
    [PostgreSqlFact]
    public async Task ListClaims_UsesContractDefaults()
    {
        var marker = Guid.NewGuid().ToString("N");
        var claim = await _fixture.SeedClaimAsync(
            $"defaults-{marker}",
            "GB",
            $"defaults-type-{marker}",
            "demo-adjuster"
        );

        using var response = await _fixture.Client.GetAsync($"/api/v1/claims?search={marker}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedClaimsDto>(JsonOptions);
        Assert.NotNull(page);
        Assert.Equal(1, page.Page);
        Assert.Equal(20, page.PageSize);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(claim.Id.Value, Assert.Single(page.Items).ClaimId);
    }

    /// <summary>Searches claim references case-insensitively and applies all declared filters.</summary>
    [PostgreSqlFact]
    public async Task ListClaims_SearchAndFiltersReturnMatchingClaims()
    {
        var marker = Guid.NewGuid().ToString("N");
        var expected = await _fixture.SeedClaimAsync(
            $"FilterRef-{marker}",
            "GB",
            $"motor-{marker}",
            "demo-adjuster",
            ClaimStatus.UnderReview
        );
        await _fixture.SeedClaimAsync(
            $"FilterOther-{marker}",
            "US",
            $"motor-{marker}",
            "demo-adjuster",
            ClaimStatus.Reported
        );

        using var response = await _fixture.Client.GetAsync(
            $"/api/v1/claims?search=filterref-{marker}&status=underreview&claimType=motor-{marker}&marketCode=GB"
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedClaimsDto>(JsonOptions);
        Assert.NotNull(page);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(expected.Id.Value, page.Items.Single().ClaimId);
    }

    /// <summary>Search treats SQL LIKE wildcards as literal claim-reference characters.</summary>
    [PostgreSqlFact]
    public async Task ListClaims_SearchEscapesLikeWildcards()
    {
        var marker = Guid.NewGuid().ToString("N");
        var expected = await _fixture.SeedClaimAsync(
            $"literal%_needle-{marker}",
            "GB",
            $"wildcard-type-{marker}",
            "demo-adjuster"
        );
        await _fixture.SeedClaimAsync(
            $"literalXXneedle-{marker}",
            "GB",
            $"wildcard-type-{marker}",
            "demo-adjuster"
        );
        var search = Uri.EscapeDataString($"literal%_needle-{marker}");

        using var response = await _fixture.Client.GetAsync($"/api/v1/claims?search={search}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedClaimsDto>(JsonOptions);
        Assert.NotNull(page);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(expected.Id.Value, Assert.Single(page.Items).ClaimId);
    }

    /// <summary>Uses the requested page and page size while sorting claim references.</summary>
    [PostgreSqlFact]
    public async Task ListClaims_PaginatesAndSorts()
    {
        var marker = Guid.NewGuid().ToString("N");
        var claimType = $"page-{marker}";
        var second = await _fixture.SeedClaimAsync($"B-{marker}", "GB", claimType, "demo-adjuster");
        await _fixture.SeedClaimAsync($"A-{marker}", "GB", claimType, "demo-adjuster");

        using var response = await _fixture.Client.GetAsync(
            $"/api/v1/claims?claimType={claimType}&page=2&pageSize=1&sort=claimReference&direction=asc"
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedClaimsDto>(JsonOptions);
        Assert.NotNull(page);
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(2, page.Page);
        Assert.Equal(1, page.PageSize);
        Assert.Equal(second.Id.Value, page.Items.Single().ClaimId);
    }

    /// <summary>Uses claim ID as a stable tie-breaker when the selected sort values are equal.</summary>
    [PostgreSqlFact]
    public async Task ListClaims_UsesClaimIdAsStableTieBreakerAcrossPages()
    {
        var marker = Guid.NewGuid().ToString("N");
        var reference = $"duplicate-reference-{marker}";
        var claimType = $"duplicate-type-{marker}";
        await _fixture.SeedClaimAsync(reference, "GB", claimType, "demo-adjuster");
        await _fixture.SeedClaimAsync(reference, "GB", claimType, "demo-adjuster");
        var expectedIds = await _fixture.GetClaimIdsOrderedByIdAsync(reference);

        using var firstResponse = await _fixture.Client.GetAsync(
            $"/api/v1/claims?claimType={claimType}&sort=claimReference&direction=asc&page=1&pageSize=1"
        );
        using var secondResponse = await _fixture.Client.GetAsync(
            $"/api/v1/claims?claimType={claimType}&sort=claimReference&direction=asc&page=2&pageSize=1"
        );

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        var firstPage = await firstResponse.Content.ReadFromJsonAsync<PagedClaimsDto>(JsonOptions);
        var secondPage = await secondResponse.Content.ReadFromJsonAsync<PagedClaimsDto>(
            JsonOptions
        );
        Assert.NotNull(firstPage);
        Assert.NotNull(secondPage);
        Assert.Equal(expectedIds[0], Assert.Single(firstPage.Items).ClaimId);
        Assert.Equal(expectedIds[1], Assert.Single(secondPage.Items).ClaimId);
    }

    /// <summary>Orders claims by reported timestamp and activity timestamp, including the fallback.</summary>
    [PostgreSqlFact]
    public async Task ListClaims_SortsByReportedAtAndLastActivityAt()
    {
        var marker = Guid.NewGuid().ToString("N");
        var claimType = $"sort-{marker}";
        var reportedEarlier = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var reportedLater = new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.Zero);
        var reportedLatest = new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero);
        var activityEarlier = new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);
        var activityLater = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);

        var olderReported = await _fixture.SeedClaimAsync(
            $"reported-earlier-{marker}",
            "GB",
            claimType,
            "demo-adjuster",
            ClaimStatus.UnderReview,
            reportedAt: reportedEarlier,
            statusOccurredAt: activityLater
        );
        var newerReported = await _fixture.SeedClaimAsync(
            $"reported-later-{marker}",
            "GB",
            claimType,
            "demo-adjuster",
            reportedAt: reportedLater
        );
        var activityClaim = await _fixture.SeedClaimAsync(
            $"activity-earlier-{marker}",
            "GB",
            claimType,
            "demo-adjuster",
            ClaimStatus.UnderReview,
            reportedAt: reportedLatest,
            statusOccurredAt: activityEarlier
        );

        using var reportedResponse = await _fixture.Client.GetAsync(
            $"/api/v1/claims?claimType={claimType}&sort=reportedAt&direction=asc&pageSize=10"
        );
        Assert.Equal(HttpStatusCode.OK, reportedResponse.StatusCode);
        var reportedPage = await reportedResponse.Content.ReadFromJsonAsync<PagedClaimsDto>(
            JsonOptions
        );
        Assert.NotNull(reportedPage);
        Assert.Equal(
            new[] { olderReported.Id.Value, newerReported.Id.Value, activityClaim.Id.Value },
            reportedPage.Items.Select(item => item.ClaimId)
        );

        using var activityResponse = await _fixture.Client.GetAsync(
            $"/api/v1/claims?claimType={claimType}&sort=lastActivityAt&direction=desc&pageSize=10"
        );
        Assert.Equal(HttpStatusCode.OK, activityResponse.StatusCode);
        var activityPage = await activityResponse.Content.ReadFromJsonAsync<PagedClaimsDto>(
            JsonOptions
        );
        Assert.NotNull(activityPage);
        Assert.Equal(olderReported.Id.Value, activityPage.Items[0].ClaimId);
        Assert.Equal(activityClaim.Id.Value, activityPage.Items[1].ClaimId);
        Assert.Equal(newerReported.Id.Value, activityPage.Items[2].ClaimId);
    }

    /// <summary>Rejects invalid paging, sorting and status parameters using Problem Details.</summary>
    [PostgreSqlFact]
    public async Task ListClaims_InvalidQueryReturnsProblemDetails()
    {
        foreach (
            var query in new[]
            {
                "page=0",
                "page=-1",
                "page=abc",
                "page=2147483647&pageSize=100",
                "pageSize=0",
                "pageSize=101",
                "pageSize=abc",
                "sort=unknown",
                "sort=",
                "direction=sideways",
                "direction=",
                "direction=ASC",
                "status=unknown",
                "status=",
                "status=%20",
                "status=0",
                "claimType=%20",
                "marketCode=%20",
                $"search={new string('x', 101)}",
                "marketCode=12345678901",
            }
        )
        {
            using var response = await _fixture.Client.GetAsync($"/api/v1/claims?{query}");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.StartsWith(
                "application/problem+json",
                response.Content.Headers.ContentType?.ToString()
            );
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(400, problem.RootElement.GetProperty("status").GetInt32());
            Assert.True(problem.RootElement.TryGetProperty("errors", out _));
            Assert.True(problem.RootElement.TryGetProperty("traceId", out var traceId));
            Assert.False(string.IsNullOrWhiteSpace(traceId.GetString()));
        }
    }

    /// <summary>Returns detail, ETag and optional fields available in persistence.</summary>
    [PostgreSqlFact]
    public async Task GetClaim_ReturnsDetailAndVersionEtag()
    {
        var marker = Guid.NewGuid().ToString("N");
        var claim = await _fixture.SeedClaimAsync(
            $"detail-{marker}",
            "GB",
            $"detail-type-{marker}",
            "demo-adjuster",
            policyNumber: $"POL-{marker}"
        );
        var version = await _fixture.AddExposureSnapshotAsync(claim.Id);

        using var response = await _fixture.Client.GetAsync($"/api/v1/claims/{claim.Id.Value}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"\"{version}\"", response.Headers.ETag?.Tag);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(claim.Id.Value, body.RootElement.GetProperty("claimId").GetGuid());
        Assert.Equal($"POL-{marker}", body.RootElement.GetProperty("policyReference").GetString());
        Assert.Equal(version, body.RootElement.GetProperty("version").GetInt32());
        var exposure = body.RootElement.GetProperty("exposure");
        Assert.Equal("GBP", exposure.GetProperty("currencyCode").GetString());
        Assert.False(exposure.TryGetProperty("outstandingAmount", out _));
        Assert.False(exposure.TryGetProperty("isStale", out _));
    }

    /// <summary>Omits optional claim fields when their persisted business data is unavailable.</summary>
    [PostgreSqlFact]
    public async Task GetClaim_OmitsUnavailableOptionalFields()
    {
        var claim = await _fixture.SeedClaimAsync(
            $"optional-{Guid.NewGuid():N}",
            "GB",
            "optional-field-test",
            "demo-adjuster"
        );

        using var response = await _fixture.Client.GetAsync($"/api/v1/claims/{claim.Id.Value}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(body.RootElement.TryGetProperty("exposure", out _));
        Assert.False(body.RootElement.TryGetProperty("policyReference", out _));
        Assert.False(body.RootElement.TryGetProperty("claimant", out _));
        Assert.False(body.RootElement.TryGetProperty("lossDate", out _));
        Assert.False(body.RootElement.TryGetProperty("allowedTransitions", out _));
        Assert.Equal(
            "Synthetic API integration test claim",
            body.RootElement.GetProperty("description").GetString()
        );
    }

    /// <summary>
    /// Returns the latest persisted snapshot with exact decimal measures and no invented fields.
    /// </summary>
    [PostgreSqlFact]
    public async Task GetClaim_ExposureUsesLatestSnapshotAndPreservesDecimalMeasures()
    {
        var claim = await _fixture.SeedClaimAsync(
            $"exposure-{Guid.NewGuid():N}",
            "GB",
            "exposure-type",
            "demo-adjuster"
        );
        await _fixture.AddExposureSnapshotAsync(
            claim.Id,
            reserveAmount: 10.00000001m,
            paidAmount: 2.00000002m,
            recoveryAmount: 1.00000003m,
            asOf: new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero)
        );
        await _fixture.AddExposureSnapshotAsync(
            claim.Id,
            reserveAmount: 123456789012345.12345678m,
            paidAmount: 21.12345678m,
            recoveryAmount: 0.00000001m,
            asOf: new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero)
        );

        using var response = await _fixture.Client.GetAsync($"/api/v1/claims/{claim.Id.Value}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var exposure = body.RootElement.GetProperty("exposure");
        Assert.Equal("GBP", exposure.GetProperty("currencyCode").GetString());
        Assert.Equal(123456789012345.12345678m, exposure.GetProperty("reserveAmount").GetDecimal());
        Assert.Equal(21.12345678m, exposure.GetProperty("paidAmount").GetDecimal());
        Assert.Equal(0.00000001m, exposure.GetProperty("recoveryAmount").GetDecimal());
        Assert.Equal(
            new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero),
            exposure.GetProperty("asOf").GetDateTimeOffset()
        );
        Assert.False(exposure.TryGetProperty("outstandingAmount", out _));
        Assert.False(exposure.TryGetProperty("isStale", out _));
    }

    /// <summary>Returns the same not-found response for missing and unassigned claim IDs.</summary>
    [PostgreSqlFact]
    public async Task GetClaim_MissingOrUnassignedClaimReturnsProblemDetails404()
    {
        var claim = await _fixture.SeedClaimAsync(
            $"private-{Guid.NewGuid():N}",
            "GB",
            "private-type",
            "other-adjuster"
        );

        using var missing = await _fixture.Client.GetAsync($"/api/v1/claims/{Guid.NewGuid()}");
        using var unassigned = await _fixture.Client.GetAsync($"/api/v1/claims/{claim.Id.Value}");

        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unassigned.StatusCode);
        Assert.StartsWith(
            "application/problem+json",
            missing.Content.Headers.ContentType?.ToString()
        );
        Assert.StartsWith(
            "application/problem+json",
            unassigned.Content.Headers.ContentType?.ToString()
        );
        using var missingProblem = JsonDocument.Parse(await missing.Content.ReadAsStringAsync());
        using var unassignedProblem = JsonDocument.Parse(
            await unassigned.Content.ReadAsStringAsync()
        );
        Assert.Equal(404, missingProblem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(
            "Claim not found",
            missingProblem.RootElement.GetProperty("title").GetString()
        );
        Assert.Equal(404, unassignedProblem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(
            "Claim not found",
            unassignedProblem.RootElement.GetProperty("title").GetString()
        );
        Assert.True(missingProblem.RootElement.TryGetProperty("traceId", out _));
        Assert.True(unassignedProblem.RootElement.TryGetProperty("traceId", out _));
    }

    /// <summary>Confirms the unauthenticated demo routes are not mapped in Production.</summary>
    [PostgreSqlFact]
    public async Task QueryRoutes_AreUnavailableOutsideDevelopment()
    {
        using var productionFactory = _fixture.CreateProductionFactory();
        using var client = productionFactory.CreateClient();
        using var response = await client.GetAsync("/api/v1/claims");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var documentsResponse = await client.GetAsync(
            $"/api/v1/claims/{Guid.NewGuid()}/documents"
        );
        Assert.Equal(HttpStatusCode.NotFound, documentsResponse.StatusCode);
        using var downloadResponse = await client.GetAsync(
            $"/api/v1/claims/{Guid.NewGuid()}/documents/{Guid.NewGuid()}"
        );
        Assert.Equal(HttpStatusCode.NotFound, downloadResponse.StatusCode);
    }

    /// <summary>Publishes the approved operation IDs, response bodies and ETag metadata.</summary>
    [PostgreSqlFact]
    public async Task OpenApiDocument_DescribesClaimsQueryResponses()
    {
        using var response = await _fixture.Client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = document.RootElement.GetProperty("paths");
        var list = paths.GetProperty("/api/v1/claims").GetProperty("get");
        var detailPath = paths.GetProperty("/api/v1/claims/{claimId}");
        var detail = detailPath.GetProperty("get");
        Assert.Equal("listClaims", list.GetProperty("operationId").GetString());
        Assert.Equal("getClaim", detail.GetProperty("operationId").GetString());
        var pathParameters = detailPath.TryGetProperty("parameters", out var pathParameterArray)
            ? pathParameterArray.EnumerateArray().ToArray()
            : Array.Empty<JsonElement>();
        var operationParameters = detail.TryGetProperty(
            "parameters",
            out var operationParameterArray
        )
            ? operationParameterArray.EnumerateArray().ToArray()
            : Array.Empty<JsonElement>();
        var claimIdParameter = pathParameters
            .Concat(operationParameters)
            .Single(parameter => parameter.GetProperty("name").GetString() == "claimId");
        Assert.Equal("path", claimIdParameter.GetProperty("in").GetString());
        Assert.True(claimIdParameter.GetProperty("required").GetBoolean());
        Assert.Equal(
            "string",
            claimIdParameter.GetProperty("schema").GetProperty("type").GetString()
        );
        Assert.Equal(
            "uuid",
            claimIdParameter.GetProperty("schema").GetProperty("format").GetString()
        );
        var parameters = list.GetProperty("parameters");
        var pageParameter = parameters
            .EnumerateArray()
            .Single(parameter => parameter.GetProperty("name").GetString() == "page");
        Assert.Equal(
            "integer",
            pageParameter.GetProperty("schema").GetProperty("type").GetString()
        );
        Assert.Equal(1, pageParameter.GetProperty("schema").GetProperty("minimum").GetInt32());
        var pageSizeParameter = parameters
            .EnumerateArray()
            .Single(parameter => parameter.GetProperty("name").GetString() == "pageSize");
        Assert.Equal(1, pageSizeParameter.GetProperty("schema").GetProperty("minimum").GetInt32());
        Assert.Equal(
            100,
            pageSizeParameter.GetProperty("schema").GetProperty("maximum").GetInt32()
        );
        Assert.False(pageSizeParameter.GetProperty("schema").TryGetProperty("format", out _));
        Assert.Equal(20, pageSizeParameter.GetProperty("schema").GetProperty("default").GetInt32());
        Assert.Equal(1, pageParameter.GetProperty("schema").GetProperty("default").GetInt32());
        Assert.Equal(
            new[]
            {
                "claimType",
                "direction",
                "marketCode",
                "page",
                "pageSize",
                "search",
                "sort",
                "status",
            }.Order(),
            parameters
                .EnumerateArray()
                .Select(parameter => parameter.GetProperty("name").GetString()!)
                .Order()
        );
        var searchParameter = parameters
            .EnumerateArray()
            .Single(parameter => parameter.GetProperty("name").GetString() == "search");
        Assert.Equal(
            100,
            searchParameter.GetProperty("schema").GetProperty("maxLength").GetInt32()
        );
        var marketCodeParameter = parameters
            .EnumerateArray()
            .Single(parameter => parameter.GetProperty("name").GetString() == "marketCode");
        Assert.Equal(
            10,
            marketCodeParameter.GetProperty("schema").GetProperty("maxLength").GetInt32()
        );
        var sortParameter = parameters
            .EnumerateArray()
            .Single(parameter => parameter.GetProperty("name").GetString() == "sort");
        Assert.Equal(
            new[] { "reportedAt", "lastActivityAt", "claimReference" },
            sortParameter
                .GetProperty("schema")
                .GetProperty("enum")
                .EnumerateArray()
                .Select(value => value.GetString()!)
        );
        Assert.Equal(
            "lastActivityAt",
            sortParameter.GetProperty("schema").GetProperty("default").GetString()
        );
        var directionParameter = parameters
            .EnumerateArray()
            .Single(parameter => parameter.GetProperty("name").GetString() == "direction");
        Assert.Equal(
            new[] { "asc", "desc" },
            directionParameter
                .GetProperty("schema")
                .GetProperty("enum")
                .EnumerateArray()
                .Select(value => value.GetString()!)
        );
        Assert.Equal(
            "desc",
            directionParameter.GetProperty("schema").GetProperty("default").GetString()
        );

        var listSchemaReference = list.GetProperty("responses")
            .GetProperty("200")
            .GetProperty("content")
            .GetProperty("application/json")
            .GetProperty("schema")
            .GetProperty("$ref")
            .GetString()!;
        var listSchemaName = listSchemaReference.Split('/').Last();
        var listProperties = document
            .RootElement.GetProperty("components")
            .GetProperty("schemas")
            .GetProperty(listSchemaName)
            .GetProperty("properties");
        Assert.Equal(
            new[] { "items", "page", "pageSize", "totalCount" },
            listProperties.EnumerateObject().Select(property => property.Name).Order().ToArray()
        );
        Assert.Equal(
            new[] { "items", "page", "pageSize", "totalCount" },
            document
                .RootElement.GetProperty("components")
                .GetProperty("schemas")
                .GetProperty(listSchemaName)
                .GetProperty("required")
                .EnumerateArray()
                .Select(value => value.GetString()!)
                .Order()
                .ToArray()
        );
        var listResponses = list.GetProperty("responses");
        Assert.Equal(
            new[] { "200", "default" },
            listResponses.EnumerateObject().Select(property => property.Name).Order().ToArray()
        );
        Assert.Equal(
            "#/components/responses/Problem",
            listResponses.GetProperty("default").GetProperty("$ref").GetString()
        );
        var itemReference = listProperties
            .GetProperty("items")
            .GetProperty("items")
            .GetProperty("$ref")
            .GetString()!;
        var itemSchema = document
            .RootElement.GetProperty("components")
            .GetProperty("schemas")
            .GetProperty(itemReference.Split('/').Last())
            .GetProperty("properties");
        Assert.Equal(
            new[]
            {
                "claimId",
                "claimReference",
                "claimType",
                "status",
                "marketCode",
                "reportedAt",
                "lastActivityAt",
                "exposure",
            }
                .Order()
                .ToArray(),
            itemSchema.EnumerateObject().Select(property => property.Name).Order().ToArray()
        );
        Assert.Equal(
            new[] { "claimId", "claimReference", "claimType", "status", "marketCode" }
                .Order()
                .ToArray(),
            document
                .RootElement.GetProperty("components")
                .GetProperty("schemas")
                .GetProperty(itemReference.Split('/').Last())
                .GetProperty("required")
                .EnumerateArray()
                .Select(value => value.GetString()!)
                .Order()
                .ToArray()
        );
        var exposureSchema = ResolveSchemaDefinition(itemSchema.GetProperty("exposure"), document);
        var exposureProperties = exposureSchema.GetProperty("properties");
        Assert.Equal(
            new[]
            {
                "currencyCode",
                "reserveAmount",
                "paidAmount",
                "recoveryAmount",
                "outstandingAmount",
                "asOf",
                "isStale",
            }
                .Order()
                .ToArray(),
            exposureProperties.EnumerateObject().Select(property => property.Name).Order().ToArray()
        );
        Assert.Equal(
            "^[A-Z]{3}$",
            exposureProperties.GetProperty("currencyCode").GetProperty("pattern").GetString()
        );
        Assert.Equal(
            "double",
            exposureProperties.GetProperty("reserveAmount").GetProperty("format").GetString()
        );
        Assert.False(
            exposureProperties.GetProperty("outstandingAmount").TryGetProperty("format", out _)
        );
        Assert.False(
            exposureSchema.TryGetProperty("required", out var exposureRequired)
                && exposureRequired.GetArrayLength() > 0
        );
        var detailReference = detail
            .GetProperty("responses")
            .GetProperty("200")
            .GetProperty("content")
            .GetProperty("application/json")
            .GetProperty("schema")
            .GetProperty("$ref")
            .GetString()!;
        var detailProperties = document
            .RootElement.GetProperty("components")
            .GetProperty("schemas")
            .GetProperty(detailReference.Split('/').Last())
            .GetProperty("properties");
        Assert.Equal(
            new[]
            {
                "claimId",
                "claimReference",
                "claimType",
                "status",
                "marketCode",
                "reportedAt",
                "lastActivityAt",
                "exposure",
                "description",
                "version",
                "policyReference",
                "lossDate",
                "claimant",
                "allowedTransitions",
            }
                .Order()
                .ToArray(),
            detailProperties.EnumerateObject().Select(property => property.Name).Order().ToArray()
        );
        Assert.Equal(
            new[] { "claimId", "claimReference", "claimType", "status", "marketCode" }
                .Order()
                .ToArray(),
            document
                .RootElement.GetProperty("components")
                .GetProperty("schemas")
                .GetProperty(detailReference.Split('/').Last())
                .GetProperty("required")
                .EnumerateArray()
                .Select(value => value.GetString()!)
                .Order()
                .ToArray()
        );
        Assert.False(detailProperties.GetProperty("version").TryGetProperty("format", out _));
        Assert.Equal(
            "date-time",
            detailProperties.GetProperty("lossDate").GetProperty("format").GetString()
        );
        Assert.Equal(
            "array",
            detailProperties.GetProperty("allowedTransitions").GetProperty("type").GetString()
        );
        Assert.Equal(
            "string",
            detailProperties
                .GetProperty("allowedTransitions")
                .GetProperty("items")
                .GetProperty("type")
                .GetString()
        );
        var claimantSchema = ResolveSchemaDefinition(
            detailProperties.GetProperty("claimant"),
            document
        );
        Assert.True(claimantSchema.GetProperty("properties").TryGetProperty("displayName", out _));
        Assert.True(
            detail
                .GetProperty("responses")
                .GetProperty("200")
                .GetProperty("content")
                .GetProperty("application/json")
                .GetProperty("schema")
                .TryGetProperty("$ref", out _)
        );
        var etag = detail
            .GetProperty("responses")
            .GetProperty("200")
            .GetProperty("headers")
            .GetProperty("ETag");
        Assert.Equal("string", etag.GetProperty("schema").GetProperty("type").GetString());
        var detailResponses = detail.GetProperty("responses");
        Assert.Equal(
            new[] { "200", "404", "default" },
            detailResponses.EnumerateObject().Select(property => property.Name).Order().ToArray()
        );
        Assert.Equal(
            "Claim not found",
            detailResponses.GetProperty("404").GetProperty("description").GetString()
        );
        Assert.False(detailResponses.GetProperty("404").TryGetProperty("content", out _));
        Assert.Equal(
            "#/components/responses/Problem",
            detailResponses.GetProperty("default").GetProperty("$ref").GetString()
        );

        var problemResponse = document
            .RootElement.GetProperty("components")
            .GetProperty("responses")
            .GetProperty("Problem");
        Assert.Equal(
            "Problem Details response",
            problemResponse.GetProperty("description").GetString()
        );
        var problemSchemaReference = problemResponse
            .GetProperty("content")
            .GetProperty("application/problem+json")
            .GetProperty("schema")
            .GetProperty("$ref")
            .GetString()!;
        var problemProperties = document
            .RootElement.GetProperty("components")
            .GetProperty("schemas")
            .GetProperty(problemSchemaReference.Split('/').Last())
            .GetProperty("properties");
        Assert.Equal(
            new[] { "type", "title", "status", "detail", "instance", "traceId", "errors" }.Order(),
            problemProperties.EnumerateObject().Select(property => property.Name).Order().ToArray()
        );
        Assert.Equal(
            "uri-reference",
            problemProperties.GetProperty("type").GetProperty("format").GetString()
        );
        var errorValues = problemProperties
            .GetProperty("errors")
            .GetProperty("additionalProperties");
        Assert.Equal("array", errorValues.GetProperty("type").GetString());
        Assert.Equal("string", errorValues.GetProperty("items").GetProperty("type").GetString());
    }

    /// <summary>OpenAPI describes the authorized document download as binary octet-stream.</summary>
    [PostgreSqlFact]
    public async Task OpenApiDocument_DescribesDocumentDownloadContract()
    {
        using var response = await _fixture.Client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var operation = document
            .RootElement.GetProperty("paths")
            .GetProperty("/api/v1/claims/{claimId}/documents/{documentId}")
            .GetProperty("get");
        Assert.Equal("downloadClaimDocument", operation.GetProperty("operationId").GetString());
        var binarySchema = operation
            .GetProperty("responses")
            .GetProperty("200")
            .GetProperty("content")
            .GetProperty("application/octet-stream")
            .GetProperty("schema");
        Assert.Equal("string", binarySchema.GetProperty("type").GetString());
        Assert.Equal("binary", binarySchema.GetProperty("format").GetString());
        var headers = operation.GetProperty("responses").GetProperty("200").GetProperty("headers");
        Assert.True(headers.TryGetProperty("Content-Disposition", out _));
        Assert.Equal(
            "nosniff",
            headers
                .GetProperty("X-Content-Type-Options")
                .GetProperty("schema")
                .GetProperty("enum")[0]
                .GetString()
        );

        var upload = document
            .RootElement.GetProperty("paths")
            .GetProperty("/api/v1/claims/{claimId}/documents")
            .GetProperty("post");
        Assert.Equal("uploadClaimDocument", upload.GetProperty("operationId").GetString());
        var uploadSchema = upload
            .GetProperty("requestBody")
            .GetProperty("content")
            .GetProperty("multipart/form-data")
            .GetProperty("schema");
        Assert.Contains(
            "file",
            uploadSchema.GetProperty("required").EnumerateArray().Select(item => item.GetString())
        );
        Assert.Equal(
            "binary",
            uploadSchema
                .GetProperty("properties")
                .GetProperty("file")
                .GetProperty("format")
                .GetString()
        );
        Assert.Equal(
            500,
            uploadSchema
                .GetProperty("properties")
                .GetProperty("description")
                .GetProperty("maxLength")
                .GetInt32()
        );
        var documentResponseSchemaReference = upload
            .GetProperty("responses")
            .GetProperty("201")
            .GetProperty("content")
            .GetProperty("application/json")
            .GetProperty("schema")
            .GetProperty("$ref")
            .GetString()!;
        var documentSchema = document
            .RootElement.GetProperty("components")
            .GetProperty("schemas")
            .GetProperty(documentResponseSchemaReference.Split('/').Last());
        var requiredDocumentProperties = documentSchema
            .GetProperty("required")
            .EnumerateArray()
            .Select(item => item.GetString())
            .ToHashSet(StringComparer.Ordinal);
        Assert.Contains("documentId", requiredDocumentProperties);
        Assert.Contains("fileName", requiredDocumentProperties);
        Assert.Contains("mediaType", requiredDocumentProperties);
        Assert.Contains("sizeBytes", requiredDocumentProperties);
        Assert.Contains("uploadedAt", requiredDocumentProperties);
        Assert.Contains(
            "description",
            documentSchema.GetProperty("properties").EnumerateObject().Select(item => item.Name)
        );
        Assert.Contains(
            "uploadedBy",
            documentSchema.GetProperty("properties").EnumerateObject().Select(item => item.Name)
        );
    }

    private static JsonElement ResolveSchemaDefinition(JsonElement schema, JsonDocument document)
    {
        JsonElement reference;
        if (schema.TryGetProperty("$ref", out var directReference))
        {
            reference = directReference;
        }
        else if (schema.TryGetProperty("oneOf", out var alternatives))
        {
            reference = alternatives
                .EnumerateArray()
                .Single(alternative => alternative.TryGetProperty("$ref", out _))
                .GetProperty("$ref");
        }
        else
        {
            return schema;
        }

        var schemaName = reference.GetString()
            ?? throw new InvalidOperationException("OpenAPI schema reference must have a value.");
        return document
            .RootElement.GetProperty("components")
            .GetProperty("schemas")
            .GetProperty(schemaName.Split('/').Last());
    }

    private sealed record PagedClaimsDto(
        IReadOnlyList<ClaimListItemDto> Items,
        int Page,
        int PageSize,
        int TotalCount
    );

    private sealed record ClaimListItemDto(Guid ClaimId);
}

/// <summary>Runs the API with a Development demo identity and the dedicated PostgreSQL database.</summary>
public sealed class ClaimsQueryApiFixture : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program>? _factory;
    private readonly string? _connectionString;
    private readonly string _documentStoragePath = Path.Combine(
        Path.GetTempPath(),
        "protectyou-claim-documents",
        Guid.NewGuid().ToString("N")
    );

    /// <summary>Initializes a test host using the externally configured PostgreSQL test connection.</summary>
    public ClaimsQueryApiFixture()
    {
        _connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__ClaimsDatabase");
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            Client = new HttpClient();
            return;
        }

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration(
                (_, configuration) =>
                    configuration.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["ConnectionStrings:ClaimsDatabase"] = _connectionString,
                            ["Documents:Storage:RootPath"] = _documentStoragePath,
                        }
                    )
            );
        });
        Client = _factory.CreateClient();
    }

    /// <summary>HTTP client for the Development API.</summary>
    public HttpClient Client { get; }

    private WebApplicationFactory<Program> RequiredFactory =>
        _factory
        ?? throw new InvalidOperationException(
            "Set ConnectionStrings__ClaimsDatabase to a dedicated PostgreSQL test database."
        );

    /// <summary>Creates a Production host to verify the Development-only route gate.</summary>
    public WebApplicationFactory<Program> CreateProductionFactory()
    {
        var connectionString = _connectionString
            ?? throw new InvalidOperationException(
                "Set ConnectionStrings__ClaimsDatabase to a dedicated PostgreSQL test database."
            );

        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration(
                (_, configuration) =>
                    configuration.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["ConnectionStrings:ClaimsDatabase"] = connectionString,
                            ["Documents:Storage:RootPath"] = _documentStoragePath,
                        }
                    )
            );
        });
    }

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        if (_factory is null)
        {
            return;
        }

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        await db.Database.MigrateAsync();
    }

    /// <summary>Seeds a synthetic claim and optional policy for query tests.</summary>
    public async Task<Claim> SeedClaimAsync(
        string reference,
        string market,
        string claimType,
        string adjusterId,
        ClaimStatus status = ClaimStatus.Reported,
        string? policyNumber = null,
        DateTimeOffset? reportedAt = null,
        DateTimeOffset? statusOccurredAt = null
    )
    {
        await using var scope = RequiredFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        var claim = new Claim(
            ClaimId.New(),
            new ClaimReference(reference),
            new ClaimType(claimType),
            new MarketCode(market),
            "Synthetic API integration test claim",
            reportedAt ?? DateTimeOffset.UtcNow
        );
        claim.AssignAdjuster(new AdjusterId(adjusterId), expectedVersion: 0);
        if (status != ClaimStatus.Reported)
        {
            claim.ChangeStatus(
                status,
                expectedVersion: claim.Version,
                actorId: adjusterId,
                occurredAt: statusOccurredAt ?? DateTimeOffset.UtcNow,
                correlationId: Guid.NewGuid().ToString("N")
            );
        }

        if (policyNumber is not null)
        {
            var policy = new Policy(Guid.NewGuid(), policyNumber);
            db.Policies.Add(policy);
            claim.SetPolicy(policy.Id, claim.Version);
        }

        db.Claims.Add(claim);
        await db.SaveChangesAsync();
        return claim;
    }

    /// <summary>Runs the workbench summary query for a test-specific adjuster identity.</summary>
    public async Task<WorkbenchSummaryResponse> GetWorkbenchSummaryAsync(string adjusterId)
    {
        await using var scope = RequiredFactory.Services.CreateAsyncScope();
        var queries = scope.ServiceProvider.GetRequiredService<IWorkbenchSummaryQueryService>();
        return await queries.GetAsync(adjusterId);
    }

    /// <summary>Queries market values for a test-specific adjuster identity.</summary>
    public async Task<IReadOnlyList<MarketResponse>> GetMarketsAsync(string adjusterId)
    {
        await using var scope = RequiredFactory.Services.CreateAsyncScope();
        var queries = scope.ServiceProvider.GetRequiredService<IMarketsQueryService>();
        return await queries.GetAsync(adjusterId);
    }

    /// <summary>Returns persisted claim version and communication count for a test claim.</summary>
    public async Task<(int Version, int CommunicationCount)> GetCommunicationStateAsync(
        ClaimId claimId
    )
    {
        await using var scope = RequiredFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        var version = await db
            .Claims.AsNoTracking()
            .Where(item => item.Id == claimId)
            .Select(item => item.Version)
            .SingleAsync();
        var count = await db
            .ClaimCommunications.AsNoTracking()
            .CountAsync(item => item.ClaimId == claimId);
        return (version, count);
    }

    /// <summary>Creates a development API host with test-controlled private storage.</summary>
    public WebApplicationFactory<Program> CreateFactoryWithStorage(IPrivateDocumentStorage storage)
    {
        var connectionString = _connectionString
            ?? throw new InvalidOperationException(
                "Set ConnectionStrings__ClaimsDatabase to a dedicated PostgreSQL test database."
            );
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration(
                (_, configuration) =>
                    configuration.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["ConnectionStrings:ClaimsDatabase"] = connectionString,
                            ["Documents:Storage:RootPath"] = _documentStoragePath,
                        }
                    )
            );
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IPrivateDocumentStorage>();
                services.AddSingleton<IPrivateDocumentStorage>(storage);
            });
        });
    }

    /// <summary>Adds claim-owned document metadata using a caller-selected test storage key.</summary>
    public async Task SeedDocumentAsync(ClaimId claimId, string storageKey)
    {
        await using var scope = RequiredFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        var claim = await db.LoadClaimAsync(claimId);
        Assert.NotNull(claim);
        claim.AddDocument(
            new ClaimDocument(
                Guid.NewGuid(),
                claim.Id,
                storageKey,
                "existing.pdf",
                "application/pdf",
                12,
                DateTimeOffset.UtcNow,
                "demo-adjuster"
            ),
            claim.Version
        );
        await db.SaveChangesAsync();
    }

    /// <summary>Returns claim metadata without loading document content.</summary>
    public async Task<ClaimDocument[]> GetDocumentsAsync(ClaimId claimId)
    {
        await using var scope = RequiredFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        return await db
            .ClaimDocuments.AsNoTracking()
            .Where(document => document.ClaimId == claimId)
            .ToArrayAsync();
    }

    /// <summary>Returns claim IDs in PostgreSQL order for a duplicate-reference test fixture.</summary>
    public async Task<Guid[]> GetClaimIdsOrderedByIdAsync(string reference)
    {
        await using var scope = RequiredFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        return await db
            .Claims.AsNoTracking()
            .Where(claim => claim.Reference == new ClaimReference(reference))
            .OrderBy(claim => claim.Id)
            .Select(claim => claim.Id.Value)
            .ToArrayAsync();
    }

    /// <summary>Adds a synthetic exposure snapshot without applying a calculation.</summary>
    public async Task<int> AddExposureSnapshotAsync(
        ClaimId claimId,
        decimal reserveAmount = 100m,
        decimal paidAmount = 20m,
        decimal recoveryAmount = 5m,
        string currencyCode = "GBP",
        DateTimeOffset? asOf = null
    )
    {
        await using var scope = RequiredFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        var claim = await db.LoadClaimAsync(claimId);
        Assert.NotNull(claim);
        var currency = new CurrencyCode(currencyCode);
        claim.AddExposureSnapshot(
            new ExposureSnapshot(
                Guid.NewGuid(),
                claim.Id,
                new ExposureAmounts(
                    new Money(reserveAmount, currency),
                    new Money(paidAmount, currency),
                    new Money(recoveryAmount, currency)
                ),
                asOf ?? DateTimeOffset.UtcNow
            ),
            claim.Version
        );
        await db.SaveChangesAsync();
        return claim.Version;
    }

    /// <inheritdoc />
    public Task DisposeAsync()
    {
        Client.Dispose();
        _factory?.Dispose();
        if (Directory.Exists(_documentStoragePath))
        {
            Directory.Delete(_documentStoragePath, recursive: true);
        }
        return Task.CompletedTask;
    }
}

internal sealed class DuplicateKeyStorage(string key) : IPrivateDocumentStorage
{
    public string? DeletedKey { get; private set; }

    public Task<string> WriteAsync(Stream content, CancellationToken cancellationToken) =>
        Task.FromResult(key);

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken) =>
        Task.FromResult<Stream?>(null);

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        DeletedKey = storageKey;
        return Task.CompletedTask;
    }
}

internal sealed class FailingReadStream : Stream
{
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => 0;
    public override long Position
    {
        get => 0;
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count) =>
        throw new IOException("Injected read failure");

    public override ValueTask<int> ReadAsync(
        Memory<byte> buffer,
        CancellationToken cancellationToken = default
    ) => ValueTask.FromException<int>(new IOException("Injected read failure"));

    public override Task<int> ReadAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken
    ) => Task.FromException<int>(new IOException("Injected read failure"));

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Flush() => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) =>
        throw new NotSupportedException();
}
