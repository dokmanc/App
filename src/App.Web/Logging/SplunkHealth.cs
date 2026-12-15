namespace App.Web.Logging;

/// <summary>
/// Result of one Splunk health check.
/// </summary>
/// <param name="Status">Working, error, or disabled.</param>
/// <param name="CheckedAt">When the check finished.</param>
/// <param name="Message">Short explanation of the status.</param>
public sealed record SplunkHealth(SplunkHealthStatus Status, DateTimeOffset CheckedAt, string Message);
