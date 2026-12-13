using Microsoft.AspNetCore.Mvc;
using ProtectYou.Claims.Api.Claims;
using ProtectYou.Claims.Application.Documents;

namespace ProtectYou.Claims.Api.Documents;

/// <summary>Lists, uploads and downloads claim documents.</summary>
[ApiController]
[Route("api/v1/claims/{claimId}/documents")]
public sealed class ClaimDocumentsController(
    IClaimDocumentService documents,
    IPrivateDocumentStorage storage,
    IDocumentUploadValidator validator
) : ControllerBase
{
    /// <summary>Lists metadata for documents on the local demo adjuster's claim.</summary>
    [HttpGet(Name = "listClaimDocuments")]
    [ProducesResponseType<IReadOnlyList<ClaimDocumentResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(Guid claimId, CancellationToken cancellationToken)
    {
        var items = await documents
            .ListAsync(claimId, ClaimsDemoIdentity.AdjusterId, cancellationToken)
            .ConfigureAwait(false);
        return items is null ? ClaimNotFound() : Ok(items);
    }

    /// <summary>Uploads a validated file and stores only its metadata in the database.</summary>
    [HttpPost(Name = "uploadClaimDocument")]
    [Consumes("multipart/form-data")]
    [RequestFormLimits(MultipartBodyLengthLimit = DocumentUploadOptions.MaximumBytes + (64 * 1024))]
    [ProducesResponseType<ClaimDocumentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Upload(Guid claimId, CancellationToken cancellationToken)
    {
        if (
            !await documents
                .IsAssignedAsync(claimId, ClaimsDemoIdentity.AdjusterId, cancellationToken)
                .ConfigureAwait(false)
        )
        {
            return ClaimNotFound();
        }

        if (!Request.HasFormContentType)
        {
            return DocumentProblem(
                StatusCodes.Status400BadRequest,
                "Multipart form data is required."
            );
        }

        IFormCollection form;
        try
        {
            form = await Request.ReadFormAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidDataException)
        {
            return DocumentProblem(
                StatusCodes.Status413PayloadTooLarge,
                "The upload exceeds 10 MiB."
            );
        }

        if (form.Files.Count != 1)
        {
            return DocumentProblem(
                StatusCodes.Status400BadRequest,
                "Exactly one file is required."
            );
        }

        var file = form.Files.GetFile("file");
        if (file is null)
        {
            return DocumentProblem(StatusCodes.Status400BadRequest, "The file field is required.");
        }

        UploadValidationResult validated;
        try
        {
            validated = await validator
                .ValidateAsync(file, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (DocumentUploadException exception)
        {
            return DocumentProblem(exception.StatusCode, exception.Message);
        }

        await using var content = validated.Content;
        var description = form["description"].FirstOrDefault();
        if (description?.Length > 500)
        {
            return DocumentProblem(
                StatusCodes.Status400BadRequest,
                "Description must be 500 characters or fewer."
            );
        }

        try
        {
            var result = await documents
                .UploadAsync(
                    claimId,
                    ClaimsDemoIdentity.AdjusterId,
                    new ValidatedDocument(
                        validated.FileName,
                        validated.MediaType,
                        validated.SizeBytes,
                        content
                    ),
                    description,
                    cancellationToken
                )
                .ConfigureAwait(false);
            return result is null
                ? ClaimNotFound()
                : Created($"/api/v1/claims/{claimId}/documents/{result.DocumentId}", result);
        }
        catch (ArgumentOutOfRangeException)
        {
            return DocumentProblem(
                StatusCodes.Status400BadRequest,
                "Document metadata is invalid."
            );
        }
    }

    /// <summary>Streams an authorized claim document as an attachment.</summary>
    [HttpGet("{documentId}", Name = "downloadClaimDocument")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(FileContentResult))]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(
        Guid claimId,
        Guid documentId,
        CancellationToken cancellationToken
    )
    {
        var download = await documents
            .GetDownloadAsync(claimId, documentId, ClaimsDemoIdentity.AdjusterId, cancellationToken)
            .ConfigureAwait(false);
        if (download is null)
        {
            return ClaimNotFound();
        }

        var stream = await storage
            .OpenReadAsync(download.StorageKey, cancellationToken)
            .ConfigureAwait(false);
        if (stream is null)
        {
            return ClaimNotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.ContentDisposition =
            $"attachment; filename*=UTF-8''{Uri.EscapeDataString(download.FileName)}";
        return File(stream, "application/octet-stream");
    }

    private ObjectResult ClaimNotFound() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Claim document not found");

    private ObjectResult DocumentProblem(int statusCode, string detail) =>
        Problem(statusCode: statusCode, title: "Document request failed", detail: detail);
}
