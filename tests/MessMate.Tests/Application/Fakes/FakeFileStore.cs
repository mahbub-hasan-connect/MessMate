using MessMate.Application.Common.Interfaces;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory file storage.</summary>
internal sealed class FakeFileStore : IFileStore
{
    public Dictionary<string, byte[]> Files { get; } = [];

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default)
    {
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, cancellationToken);
        var key = $"{Guid.NewGuid():N}{extension}";
        Files[key] = copy.ToArray();
        return key;
    }

    public Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult<Stream?>(Files.TryGetValue(key, out var bytes) ? new MemoryStream(bytes) : null);

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        Files.Remove(key);
        return Task.CompletedTask;
    }
}
