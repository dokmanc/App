namespace App.Application.Logging;

/// <summary>
/// Turns an absolute PDB or compiler path into a repo-relative one when it
/// contains src\.
/// </summary>
public static class CallerFile
{
    /// <summary>
    /// Executes relativize.
    /// </summary>
    /// <param name="fullPath">The full path value.</param>
    /// <returns>The operation result.</returns>
    public static string Relativize(string? fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
        {
            return "Unknown";
        }

        string normalized = fullPath.Replace('/', '\\');
        string marker = "\\src\\";
        int index = normalized.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

        if (index >= 0)
        {
            return normalized[(index + 1)..];
        }

        return normalized;
    }
}
