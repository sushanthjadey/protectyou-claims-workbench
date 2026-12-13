namespace ProtectYou.Claims.Application.Documents;

/// <summary>Validated document facts accepted by the persistence use case.</summary>
public sealed record ValidatedDocument(
    string FileName,
    string MediaType,
    long SizeBytes,
    Stream Content
);

/// <summary>Metadata returned by authorized document operations.</summary>
public sealed record ClaimDocumentResponse(
    Guid DocumentId,
    string FileName,
    string MediaType,
    long SizeBytes,
    string? Description,
    DateTimeOffset UploadedAt,
    string UploadedBy
);

/// <summary>Private content reference and response metadata for an authorized download.</summary>
public sealed record ClaimDocumentDownload(
    string StorageKey,
    string FileName,
    string MediaType,
    long SizeBytes
);

/// <summary>Writes and retrieves content through private storage only.</summary>
public interface IPrivateDocumentStorage
{
    /// <summary>Writes content under a generated opaque key.</summary>
    Task<string> WriteAsync(Stream content, CancellationToken cancellationToken);

    /// <summary>Opens an existing private object for authorized reading.</summary>
    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken);

    /// <summary>Deletes a private object, including upload compensation.</summary>
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);
}

/// <summary>Claim-authorized document use cases.</summary>
public interface IClaimDocumentService
{
    /// <summary>Checks whether the current adjuster owns the claim.</summary>
    Task<bool> IsAssignedAsync(
        Guid claimId,
        string adjusterId,
        CancellationToken cancellationToken
    );

    /// <summary>Lists metadata for a claim assigned to the current adjuster.</summary>
    Task<IReadOnlyList<ClaimDocumentResponse>?> ListAsync(
        Guid claimId,
        string adjusterId,
        CancellationToken cancellationToken
    );

    /// <summary>Validates authorization, stores content and persists metadata.</summary>
    Task<ClaimDocumentResponse?> UploadAsync(
        Guid claimId,
        string adjusterId,
        ValidatedDocument document,
        string? description,
        CancellationToken cancellationToken
    );

    /// <summary>Finds a document only when its claim is assigned to the current adjuster.</summary>
    Task<ClaimDocumentDownload?> GetDownloadAsync(
        Guid claimId,
        Guid documentId,
        string adjusterId,
        CancellationToken cancellationToken
    );
}
