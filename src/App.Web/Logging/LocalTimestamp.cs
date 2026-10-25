using System.Globalization;

namespace App.Web.Logging;

/// <summary>
/// Provides invariant-culture formatting helpers for converting timestamps into local display strings.
/// </summary>
internal static class LocalTimestamp
{
    public const string Seconds = "yyyy-MM-dd HH:mm:ss";
    public const string Milliseconds12h = "yyyy-MM-dd hh:mm:ss.fff tt";

    /// <summary>
    /// Formats the input value for display output.
    /// </summary>
    /// <param name="value">Input value to evaluate or transform.</param>
    /// <param name="format">The format parameter.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static string Format(DateTimeOffset value, string format) =>
        value.ToLocalTime().ToString(format, CultureInfo.InvariantCulture);
}
