using System.Globalization;

namespace App.Web.Logging;

internal static class SolutionBuildStamp
{
    public const string FileName = "build-stamp.txt";

    public static DateTimeOffset? Resolve(string contentRootPath)
    {
        if (TryRead(Path.Combine(AppContext.BaseDirectory, FileName), out var stamp))
        {
            return stamp;
        }

        if (TryRead(Path.Combine(contentRootPath, FileName), out stamp))
        {
            return stamp;
        }

        var directory = new DirectoryInfo(contentRootPath);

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

    private static bool TryRead(string path, out DateTimeOffset? stamp)
    {
        stamp = null;

        if (!File.Exists(path))
        {
            return false;
        }

        var text = File.ReadAllText(path).Trim().Trim('\uFEFF');

        if (DateTimeOffset.TryParse(
            text,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var parsed))
        {
            stamp = parsed;
            return true;
        }

        return false;
    }
}
