namespace App.Web.Logging;

/// <summary>
/// Binds Splunk integration settings consumed by UI links and sink configuration.
/// </summary>
public sealed class SplunkOptions
{
    /// <summary>
    /// Gets the section name for the Splunk options.
    /// </summary>
    public const string SectionName = "Splunk";

    /// <summary>
    /// Gets or sets a value indicating whether gets or sets whether the app posts log events to the HTTP Event Collector.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the HTTP Event Collector host, without the <c>/services/collector</c> path.
    /// </summary>
    public string? HecUrl { get; set; }

    /// <summary>
    /// Gets or sets the HTTP Event Collector token.
    /// </summary>
    public string? Token { get; set; }

    /// <summary>
    /// Gets or sets the Splunk web URL used by UI links.
    /// </summary>
    public string? WebUrl { get; set; }
}
