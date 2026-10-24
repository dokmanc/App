using System.Diagnostics;
using System.Reflection;

namespace App.Web.Logging;

/// <summary>
/// Resolves the current source commit identifier from .git metadata or assembly attributes.
/// </summary>
internal static class CommitSha
{
    /// <summary>
    /// Executes resolve.
    /// </summary>
    /// <param name="workingDirectory">The working directory value.</param>
    /// <returns>The operation result.</returns>
    public static string? Resolve(string workingDirectory)
    {
        if (TryReadGitHead(workingDirectory, out string? sha))
        {
            return sha;
        }

        if (TryReadAssemblySha(out sha))
        {
            return sha;
        }

        return null;
    }

    /// <summary>
    /// Determines whether s ha.
    /// </summary>
    /// <param name="value">The value value.</param>
    /// <returns>The computed result.</returns>
    public static bool IsSha(string? value) =>
        value is { Length: 40 } && value.All(char.IsAsciiHexDigit);

    /// <summary>
    /// Attempts to read git head.
    /// </summary>
    /// <param name="workingDirectory">The working directory value.</param>
    /// <param name="sha">The sha value.</param>
    /// <returns>The operation result.</returns>
    private static bool TryReadGitHead(string workingDirectory, out string? sha)
    {
        sha = null;

        if (!HasGitDirectory(workingDirectory))
        {
            return false;
        }

        try
        {
            ProcessStartInfo start = new("git", "rev-parse HEAD")
            {
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using Process? process = Process.Start(start);

            if (process is null)
            {
                return false;
            }

            string output = process.StandardOutput.ReadToEnd().Trim();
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

    /// <summary>
    /// Attempts to read assembly sha.
    /// </summary>
    /// <param name="sha">The sha value.</param>
    /// <returns>The operation result.</returns>
    private static bool TryReadAssemblySha(out string? sha)
    {
        sha = null;
        string? informational = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;

        if (string.IsNullOrWhiteSpace(informational))
        {
            return false;
        }

        int plus = informational.LastIndexOf('+');

        if (plus < 0 || plus == informational.Length - 1)
        {
            return false;
        }

        string suffix = informational[(plus + 1)..];

        if (!IsSha(suffix))
        {
            return false;
        }

        sha = suffix;
        return true;
    }

    /// <summary>
    /// Determines whether git directory.
    /// </summary>
    /// <param name="startDirectory">The start directory value.</param>
    /// <returns>The operation result.</returns>
    private static bool HasGitDirectory(string startDirectory)
    {
        DirectoryInfo? directory = new(startDirectory);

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
