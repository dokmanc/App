namespace App.Infrastructure.Data;

/// <summary>
/// Represents a caller info.
/// </summary>
/// <param name="Method">The method supplied to the operation.</param>
/// <param name="File">The file supplied to the operation.</param>
/// <param name="Line">The line supplied to the operation.</param>
internal readonly record struct CallerInfo(string Method, string File, int Line)
{
    /// <summary>
    /// Gets the unknown used by this component.
    /// </summary>
    public static CallerInfo Unknown { get; } = new("Unknown", "Unknown", 0);
}
