namespace App.Infrastructure.Logging;

/// <summary>
/// Binds the LogFiles section from appsettings.json and its environment-specific sister files, such as appsettings.Development.json.
/// The values control log-file location, size budgets, and source-link metadata.
/// </summary>
public sealed class LogFileOptions
{
    /// <summary>
    /// The section name.
    /// </summary>
    public const string SectionName = "LogFiles";

    /// <summary>
    /// The default max folder kb.
    /// </summary>
    public const long DefaultMaxFolderKb = 75L * 1024;

    /// <summary>
    /// The default max file kb.
    /// </summary>
    public const long DefaultMaxFileKb = 3072;

    /// <summary>
    /// Gets or sets the configured directory value.
    /// </summary>
    public string Directory { get; set; } = "logs";

    /// <summary>
    /// Gets or sets the configured max folder kb value.
    /// </summary>
    public long MaxFolderKb { get; set; } = DefaultMaxFolderKb;

    /// <summary>
    /// Gets or sets the configured max file kb value.
    /// </summary>
    public long MaxFileKb { get; set; } = DefaultMaxFileKb;

    /// <summary>
    /// Gets or sets gitHub repository root, e.g. https://github.com/dokmanc/App
    /// Source links append /blob/{commit-or-master}/{path}#L{line}.
    /// </summary>
    public string? RepositoryRoot { get; set; }
}
