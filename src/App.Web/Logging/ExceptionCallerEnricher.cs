using App.Application.Logging;
using Serilog.Core;
using Serilog.Events;

namespace App.Web.Logging;

/// <summary>
/// Adds CallerMethod, CallerFile, and CallerLine from the exception throw site.
/// </summary>
internal sealed class ExceptionCallerEnricher : ILogEventEnricher
{
    /// <summary>
    /// Enriches log events with additional diagnostic properties.
    /// </summary>
    /// <param name="logEvent">The log event supplied to the operation.</param>
    /// <param name="propertyFactory">The property factory supplied to the operation.</param>
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        ArgumentNullException.ThrowIfNull(propertyFactory);

        if (logEvent.Exception is null ||
            !ExceptionSite.TryCapture(logEvent.Exception, out string method, out string file, out int line))
        {
            return;
        }

        logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty("CallerMethod", method));
        logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty("CallerFile", file));
        logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty("CallerLine", line));
    }
}
