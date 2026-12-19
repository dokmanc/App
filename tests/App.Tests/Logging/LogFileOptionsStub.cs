using App.Infrastructure.Logging;
using Microsoft.Extensions.Options;

namespace App.Tests.Logging;

internal sealed class LogFileOptionsStub(LogFileOptions value) : IOptions<LogFileOptions>
{
    public LogFileOptions Value { get; } = value;
}
