namespace App.Web.Logging;

/// <summary>
/// Checks whether Splunk logging is disabled or the HTTP Event Collector is reachable.
/// </summary>
public interface ISplunkHealthCheck
{
    /// <summary>
    /// Returns the current Splunk status without sending a log event.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The status, check time, and a short message.</returns>
    Task<SplunkHealth> CheckAsync(CancellationToken cancellationToken = default);
}
