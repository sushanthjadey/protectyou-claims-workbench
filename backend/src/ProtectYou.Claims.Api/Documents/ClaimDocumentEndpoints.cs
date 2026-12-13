using ProtectYou.Claims.Application.Documents;

namespace ProtectYou.Claims.Api.Documents;

internal static class ClaimDocumentEndpoints
{
    public static RouteGroupBuilder MapClaimDocumentEndpoints(
        this IEndpointRouteBuilder endpoints,
        string demoAdjusterId
    )
    {
        var group = endpoints
            .MapGroup("/api/v1/claims/{claimId:guid}/documents")
            .WithTags("Documents");

        group
            .MapGet(
                "",
                async Task<IResult> (
                    Guid claimId,
                    IClaimDocumentService documents,
                    CancellationToken cancellationToken
                ) =>
                {
                    var items = await documents
                        .ListAsync(claimId, demoAdjusterId, cancellationToken)
                        .ConfigureAwait(false);
                    return items is null ? NotFound() : Results.Ok(items);
                }
            )
            .WithName("listClaimDocuments")
            .Produces<IReadOnlyList<ClaimDocumentResponse>>(StatusCodes.Status200OK);

        group
            .MapPost(
                "",
                async Task<IResult> (
                    Guid claimId,
                    HttpRequest request,
                    IClaimDocumentService documents,
                    DocumentUploadValidator validator,
                    CancellationToken cancellationToken
                ) =>
                {
                    if (
                        !await documents
                            .IsAssignedAsync(claimId, demoAdjusterId, cancellationToken)
                            .ConfigureAwait(false)
                    )
                    {
                        return NotFound();
                    }

                    if (!request.HasFormContentType)
                    {
                        return Problem(
                            StatusCodes.Status400BadRequest,
                            "Multipart form data is required."
                        );
                    }

                    IFormCollection form;
                    try
                    {
                        form = await request.ReadFormAsync(cancellationToken).ConfigureAwait(false);
                    }
                    catch (InvalidDataException)
                    {
                        return Problem(
                            StatusCodes.Status413PayloadTooLarge,
                            "The upload exceeds 10 MiB."
                        );
                    }

                    if (form.Files.Count != 1)
                    {
                        return Problem(
                            StatusCodes.Status400BadRequest,
                            "Exactly one file is required."
                        );
                    }

                    var file = form.Files.GetFile("file");
                    if (file is null)
                    {
                        return Problem(
                            StatusCodes.Status400BadRequest,
                            "The file field is required."
                        );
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
                        return Problem(exception.StatusCode, exception.Message);
                    }

                    await using var content = validated.Content;
                    var description = form["description"].FirstOrDefault();
                    if (description?.Length > 500)
                    {
                        return Problem(
                            StatusCodes.Status400BadRequest,
                            "Description must be 500 characters or fewer."
                        );
                    }

                    try
                    {
                        var result = await documents
                            .UploadAsync(
                                claimId,
                                demoAdjusterId,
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
                            ? NotFound()
                            : Results.Created(
                                $"/api/v1/claims/{claimId}/documents/{result.DocumentId}",
                                result
                            );
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        return Problem(
                            StatusCodes.Status400BadRequest,
                            "Document metadata is invalid."
                        );
                    }
                }
            )
            .WithName("uploadClaimDocument")
            .WithFormOptions(
                multipartBodyLengthLimit: DocumentUploadOptions.MaximumBytes + (64 * 1024)
            )
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<ClaimDocumentResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType);

        group
            .MapGet(
                "/{documentId:guid}",
                async Task<IResult> (
                    Guid claimId,
                    Guid documentId,
                    IClaimDocumentService documents,
                    IPrivateDocumentStorage storage,
                    HttpContext context,
                    CancellationToken cancellationToken
                ) =>
                {
                    var download = await documents
                        .GetDownloadAsync(claimId, documentId, demoAdjusterId, cancellationToken)
                        .ConfigureAwait(false);
                    if (download is null)
                    {
                        return NotFound();
                    }

                    var stream = await storage
                        .OpenReadAsync(download.StorageKey, cancellationToken)
                        .ConfigureAwait(false);
                    if (stream is null)
                    {
                        return NotFound();
                    }

                    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                    context.Response.Headers["Content-Disposition"] =
                        $"attachment; filename*=UTF-8''{Uri.EscapeDataString(download.FileName)}";
                    return Results.File(
                        stream,
                        "application/octet-stream",
                        enableRangeProcessing: false
                    );
                }
            )
            .WithName("downloadClaimDocument")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }

    private static IResult NotFound() =>
        Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Claim document not found"
        );

    private static IResult Problem(int statusCode, string detail) =>
        Results.Problem(statusCode: statusCode, title: "Document request failed", detail: detail);
}
