namespace MessMate.Infrastructure.Files;

/// <summary>The bytes of one uploaded file. Its owner, name and type are in <c>MemberDocument</c>.</summary>
internal sealed class StoredFile
{
    /// <summary>Random key, also kept in <c>MemberDocument.StorageKey</c>.</summary>
    public required string Key { get; init; }

    /// <summary>The file itself (at most 5 MB, checked before it gets here).</summary>
    public required byte[] Content { get; init; }
}
