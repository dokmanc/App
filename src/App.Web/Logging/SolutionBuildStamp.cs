using System.Globalization;

namespace App.Web.Logging;

/// <summary>
/// Locates and parses the persisted solution build timestamp from common output and repository paths.
/// </summary>
internal static class SolutionBuildStamp
{
    /// <summary>
    /// The file name.
    /// </summary>
    public const string FileName = "build-stamp.txt";

    /// <summary>
    /// Resolves the best available runtime value by trying configured resolution sources in order.
    /// </summary>
    /// <param name="contentRootPath">Application content root path used to resolve relative files.</param>
    /// <returns>The value produced by the operation.</returns>
    public static DateTimeOffset? Resolve(string contentRootPath)
    {
        if (TryRead(Path.Combine(AppContext.BaseDirectory, FileName), out DateTimeOffset? stamp))
        {
            return stamp;
        }

        if (TryRead(Path.Combine(contentRootPath, FileName), out stamp))
        {
            return stamp;
        }

        DirectoryInfo? directory = new(contentRootPath);

        while (directory is not null)
        {
            if (TryRead(Path.Combine(directory.FullName, "artifacts", FileName), out stamp))
            {
                return stamp;
            }

            directory = directory.Parent;
        }

        return null;
    }

    /// <summary>
    /// Attempts to read and reports success without throwing for expected miss paths.
    /// </summary>
    /// <param name="path">Filesystem path to evaluate.</param>
    /// <param name="stamp">The stamp supplied to the operation.</param>
    /// <returns>The value produced by the operation.</returns>
    private static bool TryRead(string path, out DateTimeOffset? stamp)
    {
        stamp = null;

        if (!File.Exists(path))
        {
            return false;
        }

        // The byte-order mark is not whitespace, so Trim() leaves it in place.
        string text = File.ReadAllText(path).Trim().Trim('\uFEFF');

        if (DateTimeOffset.TryParse(
            text,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out DateTimeOffset parsed))
        {
            stamp = parsed;
            return true;
        }

        return false;
    }
}
