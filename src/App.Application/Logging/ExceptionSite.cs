using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;

namespace App.Application.Logging;

/// <summary>
/// Reads the throw site from an exception stack so a log entry can link to the
/// same file and line the SQL traces use.
/// </summary>
public static class ExceptionSite
{
    private static readonly Regex asyncStateMachineMethod =
        new(@"^<(.+)>d__", RegexOptions.Compiled);

    /// <summary>
    /// Attempts to capture.
    /// </summary>
    /// <param name="exception">The exception value.</param>
    /// <param name="method">The method value.</param>
    /// <param name="file">The file value.</param>
    /// <param name="line">The line value.</param>
    /// <returns>The operation result.</returns>
    public static bool TryCapture(Exception exception, out string method, out string file, out int line)
    {
        ArgumentNullException.ThrowIfNull(exception);

        method = string.Empty;
        file = string.Empty;
        line = 0;

        StackFrame? fallback = null;
        MethodBase? fallbackMethod = null;

        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            StackTrace stack = new(current, fNeedFileInfo: true);

            for (int i = 0; i < stack.FrameCount; i++)
            {
                StackFrame? frame = stack.GetFrame(i);
                MethodBase? frameMethod = frame?.GetMethod();

                if (frame is null || frameMethod is null)
                {
                    continue;
                }

                string? fullPath = frame.GetFileName();
                int frameLine = frame.GetFileLineNumber();

                if (string.IsNullOrWhiteSpace(fullPath) || frameLine <= 0)
                {
                    continue;
                }

                if (IsApplicationSource(fullPath))
                {
                    method = MethodName(frameMethod);
                    file = CallerFile.Relativize(fullPath);
                    line = frameLine;
                    return true;
                }

                fallback ??= frame;
                fallbackMethod ??= frameMethod;
            }

            // A frame in src\ on the logged exception is the failure site.
            // Keep looking only when this exception has no source frame.
            if (current == exception && fallback is not null)
            {
                break;
            }
        }

        if (fallback is null || fallbackMethod is null)
        {
            return false;
        }

        method = MethodName(fallbackMethod);
        file = CallerFile.Relativize(fallback.GetFileName());
        line = fallback.GetFileLineNumber();
        return line > 0;
    }

    /// <summary>
    /// Determines whether application source.
    /// </summary>
    /// <param name="fullPath">The full path value.</param>
    /// <returns>The operation result.</returns>
    private static bool IsApplicationSource(string fullPath)
    {
        string normalized = fullPath.Replace('/', '\\');
        return normalized.Contains("\\src\\", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Executes method name.
    /// </summary>
    /// <param name="method">The method value.</param>
    /// <returns>The operation result.</returns>
    private static string MethodName(MethodBase method)
    {
        string methodName = method.Name;

        if (methodName is "MoveNext" || methodName.Contains('<') || methodName.Contains('>'))
        {
            Type? declaringType = method.DeclaringType;

            if (declaringType is not null)
            {
                Match match = asyncStateMachineMethod.Match(declaringType.Name);

                if (match.Success)
                {
                    return match.Groups[1].Value;
                }
            }
        }

        return string.IsNullOrEmpty(methodName) ? "Unknown" : methodName;
    }
}
