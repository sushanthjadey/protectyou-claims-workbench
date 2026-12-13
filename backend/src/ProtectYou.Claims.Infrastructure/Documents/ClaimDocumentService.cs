using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProtectYou.Claims.Application.Documents;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Infrastructure.Persistence;

namespace ProtectYou.Claims.Infrastructure.Documents;

/// <summary>Persists and retrieves documents after verifying claim assignment.</summary>
public sealed class ClaimDocumentService(
    ClaimsDbContext db,
    IPrivateDocumentStorage storage,
    TimeProvider timeProvider,
    ILogger<ClaimDocumentService> logger
) : IClaimDocumentService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ClaimDocumentResponse>?> ListAsync(
        Guid claimId,
        string adjusterId,
        CancellationToken cancellationToken
    )
    {
        var authorized = await IsAssignedAsync(claimId, adjusterId, cancellationToken)
            .ConfigureAwait(false);
        if (!authorized)
        {
            return null;
        }

        return await db
            .ClaimDocuments.AsNoTracking()
            .Where(item => item.ClaimId == new ClaimId(claimId))
            .OrderBy(item => item.UploadedAt)
            .ThenBy(item => item.Id)
            .Select(item => new ClaimDocumentResponse(
                item.Id,
                item.OriginalFileName,
                item.MediaType,
                item.SizeBytes,
                item.Description,
                item.UploadedAt,
                item.UploadedBy
            ))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ClaimDocumentResponse?> UploadAsync(
        Guid claimId,
        string adjusterId,
        ValidatedDocument document,
        string? description,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(document);
        if (description?.Length > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(description));
        }

        var claim = await db
            .Claims.SingleOrDefaultAsync(
                item =>
                    item.Id == new ClaimId(claimId)
                    && item.AssignedAdjuster == new AdjusterId(adjusterId),
                cancellationToken
            )
            .ConfigureAwait(false);
        if (claim is null)
        {
            return null;
        }

        string? storageKey = null;
        try
        {
            storageKey = await storage
                .WriteAsync(document.Content, cancellationToken)
                .ConfigureAwait(false);
            var uploadedAt = timeProvider.GetUtcNow();
            var metadata = new ClaimDocument(
                Guid.NewGuid(),
                claim.Id,
                storageKey,
                document.FileName,
                document.MediaType,
                document.SizeBytes,
                uploadedAt,
                adjusterId,
                description
            );
            claim.AddDocument(metadata, claim.Version);
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return ToResponse(metadata);
        }
        catch
        {
            if (storageKey is not null)
            {
                try
                {
                    await storage
                        .DeleteAsync(storageKey, CancellationToken.None)
                        .ConfigureAwait(false);
                }
                catch (Exception compensationError)
                {
                    logger.LogError(
                        "Document storage compensation failed for {DocumentKey}; exception type {ExceptionType}",
                        storageKey,
                        compensationError.GetType().Name
                    );
                }
            }

            throw;
        }
    }

    /// <inheritdoc />
    public async Task<ClaimDocumentDownload?> GetDownloadAsync(
        Guid claimId,
        Guid documentId,
        string adjusterId,
        CancellationToken cancellationToken
    )
    {
        var document = await db
            .ClaimDocuments.AsNoTracking()
            .Where(item =>
                item.Id == documentId
                && item.ClaimId == new ClaimId(claimId)
                && db.Claims.Any(claim =>
                    claim.Id == new ClaimId(claimId)
                    && claim.AssignedAdjuster == new AdjusterId(adjusterId)
                )
            )
            .Select(item => new ClaimDocumentDownload(
                item.StorageKey,
                item.OriginalFileName,
                item.MediaType,
                item.SizeBytes
            ))
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        return document;
    }

    /// <inheritdoc />
    public Task<bool> IsAssignedAsync(
        Guid claimId,
        string adjusterId,
        CancellationToken cancellationToken
    ) =>
        db.Claims.AnyAsync(
            claim =>
                claim.Id == new ClaimId(claimId)
                && claim.AssignedAdjuster == new AdjusterId(adjusterId),
            cancellationToken
        );

    private static ClaimDocumentResponse ToResponse(ClaimDocument item) =>
        new(
            item.Id,
            item.OriginalFileName,
            item.MediaType,
            item.SizeBytes,
            item.Description,
            item.UploadedAt,
            item.UploadedBy
        );
}
