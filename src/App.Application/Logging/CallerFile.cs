namespace App.Application.Logging;

/// <summary>
/// Turns an absolute PDB or compiler path into a repo-relative one when it
/// contains src\.
/// </summary>
public static class CallerFile
{
    /// <summary>
    /// Converts an absolute source path to a repository-relative path when possible.
    /// </summary>
    /// <param name="absoluteFullPath">The absolute full path supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    public static string Relativize(string? absoluteFullPath)
    {
        if (string.IsNullOrWhiteSpace(absoluteFullPath))
        {
            return "Unknown";
        }

        string normalized = absoluteFullPath.Replace('/', '\\');
        string marker = "\\src\\";
        int index = normalized.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

        if (index >= 0)
        {
            return normalized[(index + 1)..];
        }

        return normalized;
    }
}
