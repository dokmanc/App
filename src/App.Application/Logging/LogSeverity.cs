namespace App.Application.Logging;

/// <summary>
/// Names and order match Serilog <c>LogEventLevel</c> and the Level field in the JSON log.
/// I am defining my own enum to mirror Serilog's enum instead of using Serilog's enum because I did not want projects to depend on the Serilog package.
/// </summary>
public enum LogSeverity
{
    Verbose = 0,
    Debug = 1,
    Information = 2,
    Warning = 3,
    Error = 4,
    Fatal = 5,
}
