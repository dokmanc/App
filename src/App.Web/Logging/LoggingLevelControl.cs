using Serilog.Core;
using Serilog.Events;

namespace App.Web.Logging;

internal static class LoggingLevelControl
{
    public static readonly string[] LevelNames =
    [
        "Verbose", "Debug", "Information", "Warning", "Error", "Fatal"
    ];

    public static LoggingLevelSwitch CreateSwitch(IConfiguration configuration)
    {
        return new LoggingLevelSwitch(ReadConfiguredLevel(configuration));
    }

    public static bool TryParse(string? value, out LogEventLevel level)
    {
        level = LogEventLevel.Information;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        foreach (var name in LevelNames)
        {
            if (name.Equals(value, StringComparison.OrdinalIgnoreCase))
            {
                level = Enum.Parse<LogEventLevel>(name);
                return true;
            }
        }

        return false;
    }

    private static LogEventLevel ReadConfiguredLevel(IConfiguration configuration)
    {
        if (TryParse(configuration["Serilog:MinimumLevel:Default"], out var level))
        {
            return level;
        }

        return LogEventLevel.Information;
    }
}
