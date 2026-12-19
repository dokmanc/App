namespace App.Application.Logging;

/// <summary>
/// Names and order match Serilog <c>LogEventLevel</c> and the Level field in the JSON log.
/// I am defining my own enum to mirror Serilog's enum instead of using Serilog's enum because I did not want projects to depend on the Serilog package.
/// </summary>
public enum LogSeverity
{
    /// <summary>
    /// The verbose option.
    /// </summary>
    Verbose = 0,

    /// <summary>
    /// The debug option.
    /// </summary>
    Debug = 1,

    /// <summary>
    /// The information option.
    /// </summary>
    Information = 2,

    /// <summary>
    /// The warning option.
    /// </summary>
    Warning = 3,

    /// <summary>
    /// The error option.
    /// </summary>
    Error = 4,

    /// <summary>
    /// The fatal option.
    /// </summary>
    Fatal = 5,
}
