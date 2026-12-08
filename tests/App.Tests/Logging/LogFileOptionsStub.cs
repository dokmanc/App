using Microsoft.Extensions.Options;
using App.Infrastructure.Logging;

namespace App.Tests.Logging;

internal sealed class LogFileOptionsStub(LogFileOptions value) : IOptions<LogFileOptions>
{
    public LogFileOptions Value { get; } = value;
}
