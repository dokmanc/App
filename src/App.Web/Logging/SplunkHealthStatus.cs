namespace App.Web.Logging;

/// <summary>
/// Reports whether the app can use the Splunk HTTP Event Collector.
/// </summary>
public enum SplunkHealthStatus
{
    /// <summary>
    /// The collector health endpoint reported that HEC is healthy.
    /// </summary>
    Working,

    /// <summary>
    /// Splunk is enabled, but the collector could not be confirmed healthy.
    /// </summary>
    Error,

    /// <summary>
    /// Splunk logging is turned off, or the collector reported that HEC is disabled.
    /// </summary>
    Disabled,
}
