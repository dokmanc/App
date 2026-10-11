using System.Globalization;

namespace App.Application.Logging;

public static class LogFileNames
{
    public const string  LogFileSuffix = ".log.csv";
    public const string DateFormat = "yyyy-MM-dd";
    public const string StampFormat = "yyyyMMdd-HHmm";

    /// <summary>
    /// Creates a log file name from a local creation time by truncating to the minute, formatting the timestamp,
    /// optionally appending a sequence, and appending the log file suffix.
    /// </summary>
    /// <remarks>
    /// The timestamp is produced by setting seconds to zero and formatting with CultureInfo.InvariantCulture using the
    /// format yyyyMMdd-HHmm. If the sequence is greater than zero, a dash is appended followed by the sequence number without padding.
    /// </remarks>
    /// <param name="createdLocal">
    /// Local creation time; seconds and subseconds are truncated to the minute.
    /// </param>
    /// <param name="sequence">
    /// Optional sequence number; when greater than zero it is appended without leading zeros preceded by '-'.
    /// </param>
    /// <returns>
    /// A formatted log file name: the timestamp (formatted using StampFormat with CultureInfo.InvariantCulture), an
    /// optional '-{sequence number}', and the LogFileSuffix.
    /// </returns>
    public static string Create(DateTime createdLocal, int sequence = 0)
    {
        if (createdLocal.Kind != DateTimeKind.Local)
        {
            throw new ArgumentException("Parameter must be a local DateTime.", nameof(createdLocal));
        }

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
            stamp += "-" + sequence.ToString(CultureInfo.InvariantCulture);
        }

        return stamp + LogFileSuffix;
    }

    /// <summary>
    /// Tries to parse a log file name and extract the date. THe log file name is expected to be in the format
    /// yyyyMMdd-HHmm-NNN.log.csv or yyyy-MM-dd.log.csv. If the parsing succeeds, the extracted date is returned in the
    /// out parameter.
    /// </summary>
    /// <param name="fileName">The log file name to parse.</param>
    /// <param name="date">
    /// When this method returns, contains the extracted date if the parsing succeeded, or the default value if the
    /// parsing failed.
    /// </param>
    /// <returns>true if the parsing succeeded; otherwise, false.</returns>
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

    /// <summary>
    /// Tries to parse a log file name and extract the timestamp and sequence. The log file name is
    /// yyyyMMdd-HHmm[-N+].log.csv, where N+ is an optional sequence of digits, or the legacy form yyyy-MM-dd.log.csv.
    /// If parsing succeeds, the extracted stamp is returned in the out parameter. Sequence is the numeric value, or 0 when the name has no sequence.
    /// </summary>
    /// <param name="fileName">The log file name to parse.</param>
    /// <param name="stamp">
    /// When this method returns, contains the extracted timestamp and sequence if parsing succeeded, or the default value if
    /// parsing failed.
    /// </param>
    /// <returns>true if parsing succeeded; otherwise, false.</returns>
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

        string token = fileName[..^LogFileSuffix.Length];                                                               // {NOTE} unfiled/vJKT1UrErXqc4BZJFyRJka.md {EDIT} {DELETE}

        if (DateOnly.TryParseExact(
                token,
                DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateOnly legacyDate))
        {
            stamp = new LogFileStamp(
                legacyDate,
                legacyDate.ToDateTime(TimeOnly.MinValue),                                                               // {NOTE} unfiled/55xAnMENsbd1og3dtwR7iv.md {EDIT} {DELETE}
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
            if (parts[2].Length == 0 ||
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
