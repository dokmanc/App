using System.Globalization;

namespace App.Domain;

/// <summary>
/// Version of a stored rate row, taken from its UPD_TS column. A form carries
/// the version it was loaded with, and a write is refused when the stored value
/// has moved on, which means another session saved first.
/// </summary>
/// <param name="Ticks">The ticks supplied to the operation.</param>
public readonly record struct RateVersion(long Ticks)
{
    /// <summary>Gets no version, which is the state of a rate that is not stored yet.</summary>
    public static RateVersion None => default;

    /// <summary>
    /// Gets a value indicating whether this version represents a persisted row timestamp.
    /// </summary>
    public bool HasValue => this.Ticks != 0;

    /// <summary>
    /// Version to write with the next save. Truncated to the precision the
    /// column can hold so the value read back equals the value written.
    /// </summary>
    /// <returns>The result of stamp.</returns>
    /// <param name="now">The now supplied to the operation.</param>
    public static RateVersion Stamp(DateTimeOffset now)
    {
        long ticks = now.UtcDateTime.Ticks;
        return new RateVersion(ticks - (ticks % TicksPerMicrosecond));
    }

    /// <summary>
    /// Creates a value from timestamp.
    /// </summary>
    /// <param name="timestamp">The timestamp supplied to the operation.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateVersion FromTimestamp(DateTime? timestamp) =>
        timestamp is null ? None : new RateVersion(timestamp.Value.Ticks);

    /// <summary>
    /// Parses the supplied version token into a strongly typed rate version.
    /// </summary>
    /// <param name="token">The token supplied to the operation.</param>
    /// <returns>The value produced by this evaluation.</returns>
    public static RateVersion Parse(string? token) =>
        long.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out long ticks)
            ? new RateVersion(ticks)
            : None;

    /// <summary>Unspecified kind, because UPD_TS carries no zone. The value is UTC.</summary>
    /// <returns>The result of to timestamp.</returns>
    public DateTime ToTimestamp() => new(this.Ticks);

    /// <summary>Opaque token for a hidden form field: exact, and free of date formatting.</summary>
    /// <returns>The result of to token.</returns>
    public string ToToken() => this.Ticks.ToString(CultureInfo.InvariantCulture);

    /// <summary>UPD_TS holds microseconds, so a stamp is rounded down to match.</summary>
    private const long TicksPerMicrosecond = 10;
}
