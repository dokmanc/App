using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Json;

namespace App.Web.Logging;

/// <summary>
/// Formats Serilog events as JSON while omitting configured property names from the serialized payload.
/// </summary>
internal sealed class ExcludingLogPropertiesJsonFormatter : ITextFormatter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ExcludingLogPropertiesJsonFormatter"/> class.
    /// </summary>
    /// <param name="excludedPropertyNames">The excluded property names supplied to the operation.</param>
    public ExcludingLogPropertiesJsonFormatter(IEnumerable<string> excludedPropertyNames)
    {
        ArgumentNullException.ThrowIfNull(excludedPropertyNames);
        this.excludedPropertyNames = new HashSet<string>(excludedPropertyNames, StringComparer.Ordinal);
    }

    /// <summary>
    /// Formats the input value for display output.
    /// </summary>
    /// <param name="logEvent">The log event supplied to the operation.</param>
    /// <param name="output">The output supplied to the operation.</param>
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

#pragma warning disable S3267
        foreach (KeyValuePair<string, LogEventPropertyValue> property in logEvent.Properties)
        {
            if (!this.excludedPropertyNames.Contains(property.Key))
            {
                filteredProperties.Add(new LogEventProperty(property.Key, property.Value));
            }
        }
#pragma warning restore S3267

        LogEvent sanitizedEvent = new(
            logEvent.Timestamp,
            logEvent.Level,
            logEvent.Exception,
            logEvent.MessageTemplate,
            filteredProperties);

        this.inner.Format(sanitizedEvent, output);
    }

    private readonly JsonFormatter inner = new(renderMessage: true);
    private readonly HashSet<string> excludedPropertyNames;

    /// <summary>
    /// Evaluates whether excluded property.
    /// </summary>
    /// <param name="logEvent">The log event supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private bool HasExcludedProperty(LogEvent logEvent) =>
        logEvent.Properties.Keys.Any(name => this.excludedPropertyNames.Contains(name));
}
