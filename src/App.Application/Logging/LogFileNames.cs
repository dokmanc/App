using System.Globalization;

namespace RazorApp.Application.Logging;

public static class LogFileNames
{
    public const string Suffix = ".log.csv";
    public const string DateFormat = "yyyy-MM-dd";

    public static string Create(DateOnly date) =>
        date.ToString(DateFormat, CultureInfo.InvariantCulture) + Suffix;

    public static string Create(DateTime date) =>
        Create(DateOnly.FromDateTime(date));

    public static bool TryParse(string? fileName, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        fileName = Path.GetFileName(fileName);
        if (!fileName.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var stamp = fileName[..^Suffix.Length];
        return DateOnly.TryParseExact(
            stamp,
            DateFormat,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out date);
    }
}
