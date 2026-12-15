namespace App.Infrastructure.Data;

internal readonly record struct CallerInfo(string Method, string File, int Line)
{
    /// <summary>
    /// Gets the unknown used by this component.
    /// </summary>
    public static CallerInfo Unknown { get; } = new("Unknown", "Unknown", 0);
}
