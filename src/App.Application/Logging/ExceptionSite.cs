using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;

namespace App.Application.Logging;

/// <summary>
/// Reads the throw site from an exception stack so a log entry can link to the
/// same file and line the SQL traces use.
/// </summary>
public static partial class ExceptionSite
{
    /// <summary>
    /// Reads the throw site from <paramref name="exception"/> into
    /// <paramref name="methodName"/>, <paramref name="file"/>, and <paramref name="line"/>,
    /// and returns whether a site with a file and line was found.
    /// </summary>
    /// <param name="exception">Exception associated with the operation, when available.</param>
    /// <param name="methodName">The method name supplied to the operation.</param>
    /// <param name="file">The file supplied to the operation.</param>
    /// <param name="line">The line supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
#pragma warning disable S3776
    public static bool TryCapture(Exception exception, out string methodName, out string file, out int line)
#pragma warning restore S3776
    {
        ArgumentNullException.ThrowIfNull(exception);

        methodName = string.Empty;
        file = string.Empty;
        line = 0;

        StackFrame? fallbackStackFrame = null;
        MethodBase? fallbackMethod = null;

        // {NOTE} unfiled/gKBuxiCxDWWg8KNTPZ7u65.md {EDIT} {DELETE}
        for (
             Exception? currentException = exception;
             currentException is not null;
             currentException = currentException.InnerException)
        {
            StackTrace stackTrace = new(currentException, fNeedFileInfo: true);

            for (int i = 0; i < stackTrace.FrameCount; i++)
            {
                StackFrame? stackFrame = stackTrace.GetFrame(i);
                MethodBase? frameMethod = stackFrame?.GetMethod();

                if (stackFrame is null || frameMethod is null)
                {
                    continue;
                }

                string? fullPath = stackFrame.GetFileName();
                int frameLineNumber = stackFrame.GetFileLineNumber();

                if (string.IsNullOrWhiteSpace(fullPath) || frameLineNumber <= 0)
                {
                    continue;
                }

                if (IsApplicationSource(fullPath))
                {
                    methodName = MethodName(frameMethod);
                    file = CallerFile.Relativize(fullPath);
                    line = frameLineNumber;
                    return true;
                }

                fallbackStackFrame ??= stackFrame;
                fallbackMethod ??= frameMethod;
            }

            // A frame in src\ on the logged exception is the failure site.
            // Keep looking only when this exception has no source frame.
            if (currentException == exception && fallbackStackFrame is not null)
            {
                break;
            }
        }

        if (fallbackStackFrame is null || fallbackMethod is null)
        {
            return false;
        }

        methodName = MethodName(fallbackMethod);
        file = CallerFile.Relativize(fallbackStackFrame.GetFileName());
        line = fallbackStackFrame.GetFileLineNumber();
        return line > 0;
    }

    [GeneratedRegex("^<(.+)>d__")]
    private static partial Regex AsyncStateMachineMethod();                         // {NOTE} unfiled/976GqpZLQb9HW9jkU2WaTb.md {EDIT} {DELETE}

    /// <summary>
    /// Evaluates whether <paramref name="fullPath"/> contains the case-insensitive string "\src\".
    /// </summary>
    /// <param name="fullPath">The full path supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private static bool IsApplicationSource(string fullPath)
    {
        string normalized = fullPath.Replace('/', '\\');
        return normalized.Contains("\\src\\", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Builds a stable method name for logging from reflection metadata.
    /// </summary>
    /// <param name="method">The method supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private static string MethodName(MethodBase method)
    {
        string methodName = method.Name;

        if (methodName is "MoveNext" || methodName.Contains('<') || methodName.Contains('>'))
        {
            Type? declaringType = method.DeclaringType;

            if (declaringType is not null)
            {
                Match match = AsyncStateMachineMethod().Match(declaringType.Name);

                if (match.Success)
                {
                    return match.Groups[1].Value;
                }
            }
        }

        return string.IsNullOrEmpty(methodName) ? "Unknown" : methodName;
    }
}
