namespace App.Infrastructure.Logging;

/// <summary>
/// Binds settings that control log-file location, size budgets, and source-link metadata.
/// </summary>
public sealed class LogFileOptions
{
    public const string SectionName = "LogFiles";

    /// <summary>
    /// Gets or sets the directory used by this log file options.
    /// </summary>
    public string Directory { get; set; } = "logs";

    public const long DefaultMaxFolderKb = 75L * 1024;

    /// <summary>
    /// Gets or sets the max folder KB used by this log file options.
    /// </summary>
    public long MaxFolderKb { get; set; } = DefaultMaxFolderKb;

    public const long DefaultMaxFileKb = 3072;

    /// <summary>
    /// Gets or sets the max file KB used by this log file options.
    /// </summary>
    public long MaxFileKb { get; set; } = DefaultMaxFileKb;

    /// <summary>
    /// GitHub repository root, e.g. https://github.com/dokmanc/App
    /// Source links append /blob/{commit-or-master}/{path}#L{line}.
    /// </summary>
    public string? RepositoryRoot { get; set; }
}
