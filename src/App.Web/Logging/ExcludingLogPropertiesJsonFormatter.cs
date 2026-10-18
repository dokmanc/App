using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Json;

namespace App.Web.Logging;

internal sealed class ExcludingLogPropertiesJsonFormatter : ITextFormatter
{
    private readonly JsonFormatter inner = new(renderMessage: true);
    private readonly HashSet<string> excludedPropertyNames;

    public ExcludingLogPropertiesJsonFormatter(IEnumerable<string> excludedPropertyNames)
    {
        ArgumentNullException.ThrowIfNull(excludedPropertyNames);
        this.excludedPropertyNames = new HashSet<string>(excludedPropertyNames, StringComparer.Ordinal);
    }

    public void Format(LogEvent logEvent, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        ArgumentNullException.ThrowIfNull(output);

        if (!HasExcludedProperty(logEvent))
        {
            this.inner.Format(logEvent, output);
            return;
        }

        List<LogEventProperty> filteredProperties = new(logEvent.Properties.Count);

        foreach (KeyValuePair<string, LogEventPropertyValue> property in logEvent.Properties)
        {
            if (!this.excludedPropertyNames.Contains(property.Key))
            {
                filteredProperties.Add(new LogEventProperty(property.Key, property.Value));
            }
        }

        LogEvent sanitizedEvent = new(
            logEvent.Timestamp,
            logEvent.Level,
            logEvent.Exception,
            logEvent.MessageTemplate,
            filteredProperties);

        this.inner.Format(sanitizedEvent, output);
    }

    private bool HasExcludedProperty(LogEvent logEvent)
    {
        foreach (string propertyName in logEvent.Properties.Keys)
        {
            if (this.excludedPropertyNames.Contains(propertyName))
            {
                return true;
            }
        }

        return false;
    }
}
