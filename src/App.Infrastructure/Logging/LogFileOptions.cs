namespace App.Infrastructure.Logging;

public sealed class LogFileOptions
{
    public const string SectionName = "LogFiles";

    public string Directory { get; set; } = "logs";

    public const long DefaultMaxFolderKB = 75L * 1024;

    public long MaxFolderKB { get; set; } = DefaultMaxFolderKB;

    public const long DefaultMaxFileKB = 3072;

    public long MaxFileKB { get; set; } = DefaultMaxFileKB;

    /// <summary>
    /// GitHub repository root, e.g. https://github.com/dokmanc/App
    /// Source links append /blob/{commit-or-master}/{path}#L{line}.
    /// </summary>
    public string? RepositoryRoot { get; set; }
}
