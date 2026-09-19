namespace RazorApp.Infrastructure.Logging;

public sealed class LogFileOptions
{
    public const string SectionName = "LogFiles";

    public string Directory { get; set; } = "logs";

    public int RetainedDays { get; set; } = 31;
}
