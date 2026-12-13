namespace ProtectYou.Claims.Domain.Claims;

/// <summary>Claim-owned document metadata that refers to private storage.</summary>
public sealed class ClaimDocument
{
    /// <summary>Creates claim document metadata.</summary>
    public ClaimDocument(
        Guid id,
        ClaimId claimId,
        string storageKey,
        string originalFileName,
        string mediaType,
        long sizeBytes
    )
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A document identifier is required.", nameof(id));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(storageKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(originalFileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaType);
        ArgumentOutOfRangeException.ThrowIfNegative(sizeBytes);

        Id = id;
        ClaimId = claimId;
        StorageKey = storageKey;
        OriginalFileName = originalFileName;
        MediaType = mediaType;
        SizeBytes = sizeBytes;
    }

    /// <summary>The metadata identity.</summary>
    public Guid Id { get; }

    /// <summary>The owning claim.</summary>
    public ClaimId ClaimId { get; }

    /// <summary>The opaque private-storage reference, never a client filename.</summary>
    public string StorageKey { get; }

    /// <summary>The untrusted display filename.</summary>
    public string OriginalFileName { get; }

    /// <summary>The server-detected media type.</summary>
    public string MediaType { get; }

    /// <summary>The content size in bytes.</summary>
    public long SizeBytes { get; }
}
