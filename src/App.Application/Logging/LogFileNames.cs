using System.Globalization;

namespace App.Application.Logging;

public static class LogFileNames
{
    public const string  LogFileSuffix = ".log.csv";
    public const string DateFormat = "yyyy-MM-dd";
    public const string StampFormat = "yyyyMMdd-HHmm";

    public static string Create(DateTime createdLocal, int sequence = 0)
    {
        DateTime minute = new DateTime(
            createdLocal.Year,
            createdLocal.Month,
            createdLocal.Day,
            createdLocal.Hour,
            createdLocal.Minute,
            0,
            createdLocal.Kind);

        string? stamp = minute.ToString(StampFormat, CultureInfo.InvariantCulture);

        if (sequence > 0)
        {
            stamp += "-" + sequence.ToString("000", CultureInfo.InvariantCulture);
        }

        return stamp + LogFileSuffix;
    }

    public static bool TryParse(string? fileName, out DateOnly date)
    {
        if (TryParse(fileName, out LogFileStamp stamp))
        {
            date = stamp.Date;
            return true;
        }

        date = default;
        return false;
    }

    public static bool TryParse(string? fileName, out LogFileStamp stamp)
    {
        stamp = default!;

        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        fileName = Path.GetFileName(fileName);

        if (!fileName.EndsWith(LogFileSuffix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string token = fileName[..^LogFileSuffix.Length];

        if (DateOnly.TryParseExact(
                token,
                DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateOnly legacyDate))
        {
            stamp = new LogFileStamp(
                legacyDate,
                legacyDate.ToDateTime(TimeOnly.MinValue),
                0,
                fileName);
            return true;
        }

        string[]? parts = token.Split('-');

        if (parts.Length is not (2 or 3) ||
            parts[0].Length != 8 ||
            parts[1].Length != 4)
        {
            return false;
        }

        if (!DateOnly.TryParseExact(
                parts[0],
                "yyyyMMdd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            return false;
        }

        if (!TimeOnly.TryParseExact(
                parts[1],
                "HHmm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var time))
        {
            return false;
        }

        int sequence = 0;

        if (parts.Length == 3)
        {
            if (parts[2].Length != 3 ||
                !parts[2].All(char.IsDigit) ||
                !int.TryParse(parts[2], CultureInfo.InvariantCulture, out sequence) ||
                sequence < 0)
            {
                return false;
            }
        }

        stamp = new LogFileStamp(
            date,
            date.ToDateTime(time),
            sequence,
            fileName);

        return true;
    }
}
