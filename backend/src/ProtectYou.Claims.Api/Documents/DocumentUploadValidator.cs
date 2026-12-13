using Microsoft.Extensions.Options;

namespace ProtectYou.Claims.Api.Documents;

internal sealed class DocumentUploadOptions
{
    public const long MaximumBytes = 10 * 1024 * 1024;
    public List<AllowedDocumentFormat> AllowedFormats { get; set; } = [];
}

internal sealed class AllowedDocumentFormat
{
    public string Extension { get; set; } = string.Empty;
    public string MediaType { get; set; } = string.Empty;
}

/// <summary>File metadata and validated content returned by the upload validator.</summary>
/// <param name="FileName">Normalized original file name for display metadata.</param>
/// <param name="MediaType">Media type detected from the file content.</param>
/// <param name="SizeBytes">Validated file size in bytes.</param>
/// <param name="Content">Validated file content stream.</param>
public sealed record UploadValidationResult(
    string FileName,
    string MediaType,
    long SizeBytes,
    Stream Content
);

/// <summary>Validates uploaded file size, configured format and detected file signature.</summary>
public interface IDocumentUploadValidator
{
    /// <summary>Validates and reads an uploaded file into a seekable stream.</summary>
    Task<UploadValidationResult> ValidateAsync(IFormFile file, CancellationToken cancellationToken);
}

internal sealed class DocumentUploadValidator(IOptions<DocumentUploadOptions> options)
    : IDocumentUploadValidator
{
    private readonly Dictionary<string, string> _formats = ValidateConfiguration(options.Value);

    public async Task<UploadValidationResult> ValidateAsync(
        IFormFile file,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Length == 0)
        {
            throw new DocumentUploadException(
                StatusCodes.Status400BadRequest,
                "The document cannot be empty."
            );
        }

        if (file.Length > DocumentUploadOptions.MaximumBytes)
        {
            throw new DocumentUploadException(
                StatusCodes.Status413PayloadTooLarge,
                "The document must be between 1 byte and 10 MiB."
            );
        }

        var fileName = file.FileName.Replace('\\', '/').Split('/').Last();
        if (
            string.IsNullOrWhiteSpace(fileName)
            || fileName.Length > 255
            || fileName.Any(char.IsControl)
        )
        {
            throw new DocumentUploadException(
                StatusCodes.Status400BadRequest,
                "A valid display filename is required."
            );
        }

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!_formats.TryGetValue(extension, out var mediaType))
        {
            throw new DocumentUploadException(
                StatusCodes.Status415UnsupportedMediaType,
                "The document extension is not allowed."
            );
        }

        var buffer = new byte[checked((int)file.Length)];
        await using (var source = file.OpenReadStream())
        {
            var offset = 0;
            while (offset < buffer.Length)
            {
                var read = await source
                    .ReadAsync(buffer.AsMemory(offset), cancellationToken)
                    .ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }

                offset += read;
            }

            if (offset != buffer.Length || source.ReadByte() != -1)
            {
                throw new DocumentUploadException(
                    StatusCodes.Status413PayloadTooLarge,
                    "The document exceeds the 10 MiB limit."
                );
            }
        }

        if (!HasSignature(extension, buffer))
        {
            throw new DocumentUploadException(
                StatusCodes.Status415UnsupportedMediaType,
                "The document content does not match an allowed file format."
            );
        }

        return new UploadValidationResult(
            fileName,
            mediaType,
            buffer.LongLength,
            new MemoryStream(buffer, writable: false)
        );
    }

    private static Dictionary<string, string> ValidateConfiguration(DocumentUploadOptions options)
    {
        if (options.AllowedFormats.Count == 0)
        {
            throw new InvalidOperationException("At least one document format must be configured.");
        }

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var format in options.AllowedFormats)
        {
            var extension = format.Extension.Trim().ToLowerInvariant();
            var expectedMediaType = extension switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                _ => string.Empty,
            };
            if (
                string.IsNullOrEmpty(expectedMediaType)
                || !string.Equals(
                    format.MediaType.Trim(),
                    expectedMediaType,
                    StringComparison.OrdinalIgnoreCase
                )
                || !result.TryAdd(extension, format.MediaType.Trim().ToLowerInvariant())
            )
            {
                throw new InvalidOperationException(
                    "Configured document format is invalid or duplicated."
                );
            }
        }

        return result;
    }

    private static bool HasSignature(string extension, ReadOnlySpan<byte> bytes) =>
        extension switch
        {
            ".pdf" => bytes.StartsWith("%PDF-"u8),
            ".png" => bytes.StartsWith(
                new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }
            ),
            ".jpg" or ".jpeg" => bytes.Length >= 3
                && bytes[0] == 0xff
                && bytes[1] == 0xd8
                && bytes[2] == 0xff,
            _ => false,
        };
}

/// <summary>Indicates that an uploaded file failed size or content validation.</summary>
public sealed class DocumentUploadException(int statusCode, string message) : Exception(message)
{
    /// <summary>The safe HTTP status associated with the validation failure.</summary>
    public int StatusCode { get; } = statusCode;
}
