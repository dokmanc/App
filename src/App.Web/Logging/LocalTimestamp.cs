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
    /// Executes format.
    /// </summary>
    /// <param name="value">The value value.</param>
    /// <param name="format">The format value.</param>
    /// <returns>The computed result.</returns>
    public static string Format(DateTimeOffset value, string format) =>
        value.ToLocalTime().ToString(format, CultureInfo.InvariantCulture);
}
