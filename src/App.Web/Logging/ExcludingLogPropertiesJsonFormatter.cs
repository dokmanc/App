using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Json;

namespace App.Web.Logging;

/// <summary>
/// Formats Serilog events as JSON while omitting configured property names from the serialized payload.
/// </summary>
internal sealed class ExcludingLogPropertiesJsonFormatter : ITextFormatter
{
    private readonly JsonFormatter inner = new(renderMessage: true);
    private readonly HashSet<string> excludedPropertyNames;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExcludingLogPropertiesJsonFormatter"/> class.
    /// </summary>
    public ExcludingLogPropertiesJsonFormatter(IEnumerable<string> excludedPropertyNames)
    {
        ArgumentNullException.ThrowIfNull(excludedPropertyNames);
        this.excludedPropertyNames = new HashSet<string>(excludedPropertyNames, StringComparer.Ordinal);
    }

    /// <summary>
    /// Formats the input value for display output.
    /// </summary>
    /// <param name="logEvent">The log event parameter.</param>
    /// <param name="output">The output parameter.</param>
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

    /// <summary>
    /// Evaluates whether excluded property.
    /// </summary>
    /// <param name="logEvent">The log event parameter.</param>
    /// <returns>The value produced by the operation.</returns>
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
