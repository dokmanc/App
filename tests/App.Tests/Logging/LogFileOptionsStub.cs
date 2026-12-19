using App.Infrastructure.Logging;
using Microsoft.Extensions.Options;

namespace App.Tests.Logging;

/// <summary>
/// Represents a log file options stub.
/// </summary>
/// <param name="value">Value to process.</param>
internal sealed class LogFileOptionsStub(LogFileOptions value) : IOptions<LogFileOptions>
{
    /// <summary>
    /// Gets the value.
    /// </summary>
    public LogFileOptions Value { get; } = value;
}
