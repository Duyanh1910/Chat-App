using System.Globalization;
using ChatApp.Application.Messages.Services;

namespace ChatApp.Infrastructure.Files;

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;
    private readonly string _rootPathPrefix;

    public LocalFileStorage(string rootPath)
    {
        _rootPath = Path.GetFullPath(rootPath);
        _rootPathPrefix = _rootPath + Path.DirectorySeparatorChar;
        Directory.CreateDirectory(_rootPath);
    }

    public async Task<string> SaveAsync(
        Stream content,
        string extension,
        CancellationToken cancellationToken = default)
    {
        if (!IsSafeExtension(extension))
        {
            throw new ArgumentException("File extension is invalid.", nameof(extension));
        }

        var now = DateTimeOffset.UtcNow;
        var storageKey = Path.Combine(
                now.ToString("yyyy", CultureInfo.InvariantCulture),
                now.ToString("MM", CultureInfo.InvariantCulture),
                now.ToString("dd", CultureInfo.InvariantCulture),
                $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}")
            .Replace(Path.DirectorySeparatorChar, '/');
        var filePath = ResolvePath(storageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        try
        {
            await using var destination = new FileStream(
                filePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81_920,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            await content.CopyToAsync(destination, cancellationToken);
        }
        catch
        {
            TryDelete(filePath);
            throw;
        }

        return storageKey;
    }

    public Task<Stream?> OpenReadAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var filePath = ResolvePath(storageKey);

        Stream? stream = File.Exists(filePath)
            ? new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81_920,
                FileOptions.Asynchronous | FileOptions.SequentialScan)
            : null;

        return Task.FromResult(stream);
    }

    public Task DeleteAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var filePath = ResolvePath(storageKey);

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        return Task.CompletedTask;
    }

    private string ResolvePath(string storageKey)
    {
        var normalizedKey = storageKey.Replace('/', Path.DirectorySeparatorChar);
        var filePath = Path.GetFullPath(Path.Combine(_rootPath, normalizedKey));

        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (!filePath.StartsWith(_rootPathPrefix, comparison))
        {
            throw new InvalidOperationException("Storage key resolves outside the storage root.");
        }

        return filePath;
    }

    private static bool IsSafeExtension(string extension)
    {
        return extension.Length is >= 2 and <= 10 &&
               extension[0] == '.' &&
               extension[1..].All(char.IsLetterOrDigit);
    }

    private static void TryDelete(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        catch (IOException)
        {
            // Preserve the original write exception.
        }
        catch (UnauthorizedAccessException)
        {
            // Preserve the original write exception.
        }
    }
}
