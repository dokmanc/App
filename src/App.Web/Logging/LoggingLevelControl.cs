using Serilog.Core;
using Serilog.Events;

namespace App.Web.Logging;

/// <summary>
/// Controls the logging level of the application. 
/// </summary>
internal static class LoggingLevelControl
{
    /// <summary>
    /// An array of name strings of the defined log event levels taken from the LogEventLevel enum. This is used to
    /// validate the configured logging level.
    /// </summary>
    public static readonly string[] LevelNames = Enum.GetNames<LogEventLevel>();

    /// <summary>
    /// Creates a logging level switch initialized from the application configuration.  
    /// </summary>
    /// <param name="configuration">The application configuration that contains the configured logging level.</param>
    /// <returns>A LoggingLevelSwitch initialized with the configured logging level.</returns>
    public static LoggingLevelSwitch CreateSwitch(IConfiguration configuration)
    {
        return new LoggingLevelSwitch(ReadConfiguredLevel(configuration));
    }

    /// <summary>
    /// Reads the configured Logging level from the configuration
    /// </summary>
    /// <param name="configuration">The application configuration that contains the configured logging level.</param>
    /// <returns>The configured LogEventLevel or Information if the configuration is invalid.</returns>
    private static LogEventLevel ReadConfiguredLevel(IConfiguration configuration)
    {
        if (TryParse(configuration["Serilog:MinimumLevel:Default"], out LogEventLevel level))
        {
            return level;
        }

        return LogEventLevel.Information;
    }
    
    /// <summary>
    /// Tries to parse the given value to a LogEventLevel
    /// If the value is not a valid LogEventLevel, the level is set to Information but the method returns false
    /// </summary>
    /// <param name="value"></param>
    /// <param name="level"></param>
    /// <returns></returns>
    public static bool TryParse(string? value, out LogEventLevel level)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            level = default;
            return false;
        }

        return Enum.TryParse(value, ignoreCase: true, out level) && Enum.IsDefined(level);
    }
}
