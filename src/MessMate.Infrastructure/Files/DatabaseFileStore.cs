using MessMate.Application.Common.Interfaces;
using MessMate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Files;

/// <summary>
/// <see cref="IFileStore"/> in the database. Free hosts wipe their disk on every restart, so files kept
/// next to the app would be lost; in the database they are also part of its backups.
/// </summary>
/// <param name="dbContext">The database context.</param>
internal sealed class DatabaseFileStore(AppDbContext dbContext) : IFileStore
{
    /// <inheritdoc />
    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);

        var file = new StoredFile
        {
            Key = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}",
            Content = buffer.ToArray(),
        };
        dbContext.StoredFiles.Add(file);
        await dbContext.SaveChangesAsync(cancellationToken);
        dbContext.Entry(file).State = EntityState.Detached; // do not keep the bytes in memory
        return file.Key;
    }

    /// <inheritdoc />
    public async Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken = default)
    {
        var content = await dbContext.StoredFiles
            .Where(f => f.Key == key)
            .Select(f => f.Content)
            .SingleOrDefaultAsync(cancellationToken);
        return content is null ? null : new MemoryStream(content, writable: false);
    }

    /// <inheritdoc />
    public Task DeleteAsync(string key, CancellationToken cancellationToken = default) =>
        // Runs directly in the database: after a failed save the context still holds the failed change.
        dbContext.StoredFiles.Where(f => f.Key == key).ExecuteDeleteAsync(cancellationToken);
}
