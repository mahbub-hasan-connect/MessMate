namespace MessMate.Infrastructure.Files;

/// <summary>Where uploaded files are kept (configuration section <c>FileStorage</c>).</summary>
public sealed class FileStorageSettings
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "FileStorage";

    /// <summary>
    /// Folder for uploads. Relative paths are under the API's content root. Default <c>App_Data/uploads</c>,
    /// which is outside the public web folder and ignored by git.
    /// </summary>
    public string Root { get; set; } = Path.Combine("App_Data", "uploads");
}
