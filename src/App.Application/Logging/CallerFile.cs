namespace App.Application.Logging;

/// <summary>
/// Turns an absolute PDB or compiler path into a repo-relative one when it
/// contains src\.
/// </summary>
public static class CallerFile
{
    public static string Relativize(string? fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
        {
            return "Unknown";
        }

        var normalized = fullPath.Replace('/', '\\');
        var marker = "\\src\\";
        var index = normalized.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

        if (index >= 0)
        {
            return normalized[(index + 1)..];
        }

        return normalized;
    }
}
