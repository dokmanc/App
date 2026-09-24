using System.Diagnostics;
using System.Reflection;

namespace App.Web.Logging;

internal static class CommitSha
{
    public static string? Resolve(string workingDirectory)
    {
        if (TryReadGitHead(workingDirectory, out var sha))
        {
            return sha;
        }

        if (TryReadAssemblySha(out sha))
        {
            return sha;
        }

        return null;
    }

    public static bool IsSha(string? value) =>
        value is { Length: 40 } && value.All(char.IsAsciiHexDigit);

    private static bool TryReadGitHead(string workingDirectory, out string? sha)
    {
        sha = null;

        if (!HasGitDirectory(workingDirectory))
        {
            return false;
        }

        try
        {
            var start = new ProcessStartInfo("git", "rev-parse HEAD")
            {
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var process = Process.Start(start);

            if (process is null)
            {
                return false;
            }

            var output = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();

            if (process.ExitCode == 0 && IsSha(output))
            {
                sha = output;
                return true;
            }
        }
        catch (Exception)
        {
            return false;
        }

        return false;
    }

    private static bool TryReadAssemblySha(out string? sha)
    {
        sha = null;
        var informational = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;

        if (string.IsNullOrWhiteSpace(informational))
        {
            return false;
        }

        var plus = informational.LastIndexOf('+');

        if (plus < 0 || plus == informational.Length - 1)
        {
            return false;
        }

        var suffix = informational[(plus + 1)..];

        if (!IsSha(suffix))
        {
            return false;
        }

        sha = suffix;
        return true;
    }

    private static bool HasGitDirectory(string startDirectory)
    {
        var directory = new DirectoryInfo(startDirectory);

        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, ".git")) ||
                File.Exists(Path.Combine(directory.FullName, ".git")))
            {
                return true;
            }

            directory = directory.Parent;
        }

        return false;
    }
}
