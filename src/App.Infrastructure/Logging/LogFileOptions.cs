namespace App.Infrastructure.Logging;

public sealed class LogFileOptions
{
    public const string SectionName = "LogFiles";

    public string Directory { get; set; } = "logs";

    public const long DefaultMaxFolderKb = 75L * 1024;

    public long MaxFolderKb { get; set; } = DefaultMaxFolderKb;

    public const long DefaultMaxFileKb = 3072;

    public long MaxFileKb { get; set; } = DefaultMaxFileKb;

    /// <summary>
    /// GitHub repository root, e.g. https://github.com/dokmanc/App
    /// Source links append /blob/{commit-or-master}/{path}#L{line}.
    /// </summary>
    public string? RepositoryRoot { get; set; }
}
