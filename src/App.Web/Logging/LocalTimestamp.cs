using System.Globalization;

namespace App.Web.Logging;

internal static class LocalTimestamp
{
    public const string Seconds = "yyyy-MM-dd HH:mm:ss";
    public const string Milliseconds12h = "yyyy-MM-dd hh:mm:ss.fff tt";

    public static string Format(DateTimeOffset value, string format) =>
        value.ToLocalTime().ToString(format, CultureInfo.InvariantCulture);
}
