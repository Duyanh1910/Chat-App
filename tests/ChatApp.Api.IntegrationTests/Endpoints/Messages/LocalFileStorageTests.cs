using System.Text;
using ChatApp.Infrastructure.Files;

namespace ChatApp.Api.IntegrationTests.Endpoints.Messages;

public sealed class LocalFileStorageTests
{
    [Fact]
    public async Task SaveAndOpenRead_RoundTripsContent()
    {
        var rootPath = Path.Combine(Path.GetTempPath(), $"chatapp-storage-{Guid.NewGuid():N}");

        try
        {
            var storage = new LocalFileStorage(rootPath);
            await using var source = new MemoryStream("hello"u8.ToArray());

            var storageKey = await storage.SaveAsync(source, ".txt");
            await using var stored = await storage.OpenReadAsync(storageKey);

            Assert.NotNull(stored);
            using var reader = new StreamReader(stored!, Encoding.UTF8);
            Assert.Equal("hello", await reader.ReadToEndAsync());
        }
        finally
        {
            if (Directory.Exists(rootPath))
            {
                Directory.Delete(rootPath, recursive: true);
            }
        }
    }

    [Fact]
    public async Task OpenRead_PathTraversalKey_Throws()
    {
        var rootPath = Path.Combine(Path.GetTempPath(), $"chatapp-storage-{Guid.NewGuid():N}");

        try
        {
            var storage = new LocalFileStorage(rootPath);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => storage.OpenReadAsync("../secret.txt"));
        }
        finally
        {
            if (Directory.Exists(rootPath))
            {
                Directory.Delete(rootPath, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Save_WhenCopyFails_RemovesPartialFile()
    {
        var rootPath = Path.Combine(Path.GetTempPath(), $"chatapp-storage-{Guid.NewGuid():N}");

        try
        {
            var storage = new LocalFileStorage(rootPath);
            await using var source = new ThrowingStream();

            await Assert.ThrowsAsync<IOException>(() => storage.SaveAsync(source, ".txt"));

            Assert.Empty(Directory.EnumerateFiles(rootPath, "*", SearchOption.AllDirectories));
        }
        finally
        {
            if (Directory.Exists(rootPath))
            {
                Directory.Delete(rootPath, recursive: true);
            }
        }
    }

    private sealed class ThrowingStream : MemoryStream
    {
        public ThrowingStream()
            : base("partially written"u8.ToArray())
        {
        }

        public override ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            throw new IOException("Simulated read failure.");
        }
    }
}
