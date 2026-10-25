namespace App.Web.Logging;

/// <summary>
/// Binds Splunk integration settings consumed by UI links and sink configuration.
/// </summary>
public sealed class SplunkOptions
{
    public const string SectionName = "Splunk";

    /// <summary>
    /// Gets or sets the configured configured Splunk web URL used by UI links value.
    /// </summary>
    public string? WebUrl { get; set; }
}
