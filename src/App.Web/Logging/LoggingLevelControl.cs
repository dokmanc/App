using Serilog.Core;
using Serilog.Events;

namespace App.Web.Logging;

internal static class LoggingLevelControl
{
    public static readonly string[] LevelNames = Enum.GetNames<LogEventLevel>();

    public static LoggingLevelSwitch CreateSwitch(IConfiguration configuration)
    {
        return new LoggingLevelSwitch(ReadConfiguredLevel(configuration));
    }

    public static bool TryParse(string? value, out LogEventLevel level)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            level = default;
            return false;
        }

        return Enum.TryParse(value, ignoreCase: true, out level) && Enum.IsDefined(level);
    }

    private static LogEventLevel ReadConfiguredLevel(IConfiguration configuration)
    {
        if (TryParse(configuration["Serilog:MinimumLevel:Default"], out LogEventLevel level))
        {
            return level;
        }

        return LogEventLevel.Information;
    }
}
