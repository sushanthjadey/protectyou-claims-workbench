using System.Security;
using Microsoft.Extensions.Options;
using ProtectYou.Claims.Application.Documents;

namespace ProtectYou.Claims.Infrastructure.Documents;

/// <summary>Private local storage addressed only by server-generated opaque keys.</summary>
public sealed class LocalPrivateDocumentStorage(IOptions<DocumentStorageOptions> options)
    : IPrivateDocumentStorage
{
    private readonly string _root = PrepareRoot(options.Value.RootPath);

    /// <inheritdoc />
    public async Task<string> WriteAsync(Stream content, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        var key = Guid.NewGuid().ToString("N");
        var destination = Resolve(key);
        try
        {
            await using var output = new FileStream(
                destination,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous | FileOptions.WriteThrough
            );
            await content.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
            await output.FlushAsync(cancellationToken).ConfigureAwait(false);
            return key;
        }
        catch
        {
            if (File.Exists(destination))
            {
                File.Delete(destination);
            }

            throw;
        }
    }

    /// <inheritdoc />
    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = Resolve(storageKey);
        if (!File.Exists(path))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan
        );
        return Task.FromResult<Stream?>(stream);
    }

    /// <inheritdoc />
    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = Resolve(storageKey);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string Resolve(string key)
    {
        if (key.Length != 32 || !Guid.TryParseExact(key, "N", out _))
        {
            throw new SecurityException("Invalid private document key.");
        }

        var candidate = Path.GetFullPath(Path.Combine(_root, key));
        if (!candidate.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new SecurityException("Private document path escaped its root.");
        }

        return candidate;
    }

    private static string PrepareRoot(string rootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
        var root = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(root);
        var attributes = File.GetAttributes(root);
        if ((attributes & FileAttributes.ReparsePoint) != 0)
        {
            throw new InvalidOperationException("Document storage root cannot be a reparse point.");
        }

        return root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }
}

/// <summary>Configuration for private local document storage.</summary>
public sealed class DocumentStorageOptions
{
    /// <summary>Private data directory; must be outside the web root.</summary>
    public string RootPath { get; set; } = string.Empty;
}
