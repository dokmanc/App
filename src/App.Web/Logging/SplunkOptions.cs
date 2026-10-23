namespace App.Web.Logging;

public sealed class SplunkOptions
{
    public const string SectionName = "Splunk";

    public string? WebUrl { get; set; }
}
