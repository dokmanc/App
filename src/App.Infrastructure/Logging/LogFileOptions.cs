namespace App.Infrastructure.Logging;

public sealed class LogFileOptions
{
    public const string SectionName = "LogFiles";

    public string Directory { get; set; } = "logs";

    public int RetainedDays { get; set; } = 31;

    /// <summary>
    /// GitHub repository root, e.g. https://github.com/dokmanc/App
    /// Source links append /blob/{commit-or-master}/{path}#L{line}.
    /// </summary>
    public string? RepositoryRoot { get; set; }
}
