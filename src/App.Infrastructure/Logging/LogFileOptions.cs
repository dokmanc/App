namespace App.Infrastructure.Logging;

public sealed class LogFileOptions
{
    public const string SectionName = "LogFiles";

    public string Directory { get; set; } = "logs";

    public int RetainedDays { get; set; } = 31;

    /// <summary>
    /// GitHub blob prefix, including branch, e.g. https://github.com/dokmanc/App/blob/master/
    /// Logged caller files are appended and #L{line} is added when a line is present.
    /// </summary>
    public string? RepositoryPrefix { get; set; }
}
