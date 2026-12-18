namespace MessMate.Application.Common.Interfaces;

/// <summary>
/// Keeps uploaded files (profile photos, identity documents) outside the database. Today a folder on the
/// API's machine; on deploy it can be cloud storage without changing the Application layer.
/// </summary>
public interface IFileStore
{
    /// <summary>Saves the content under a new random key and returns that key.</summary>
    /// <param name="content">The file bytes.</param>
    /// <param name="extension">File extension including the dot, such as <c>.pdf</c>.</param>
    /// <param name="cancellationToken">Allows the caller to cancel the operation.</param>
    Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default);

    /// <summary>Opens a stored file for reading, or returns null if it is gone.</summary>
    /// <param name="key">The key <see cref="SaveAsync"/> returned.</param>
    /// <param name="cancellationToken">Allows the caller to cancel the operation.</param>
    Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Deletes a stored file; a missing file is not an error.</summary>
    /// <param name="key">The key <see cref="SaveAsync"/> returned.</param>
    /// <param name="cancellationToken">Allows the caller to cancel the operation.</param>
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);
}
