using System.Diagnostics;
using System.Reflection;

namespace App.Web.Logging;

/// <summary>
/// Resolves the current source commit identifier from .git metadata or assembly attributes.
/// </summary>
internal static class CommitSha
{
    /// <summary>
    /// Resolves the current commit SHA by first querying the local Git repository and then falling back to assembly metadata.
    /// </summary>
    /// <param name="workingDirectory">Directory used when invoking Git commands for commit resolution.</param>
    /// <returns>The resolved commit SHA when available; otherwise, <see langword="null"/>.</returns>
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
    /// Determines whether a value is a canonical 40-character hexadecimal Git SHA.
    /// </summary>
    /// <param name="value">Input value to evaluate or transform.</param>
    /// <returns><see langword="true"/> when the value matches SHA-1 formatting rules; otherwise, <see langword="false"/>.</returns>
    public static bool IsSha(string? value) =>
        value is { Length: 40 } && value.All(char.IsAsciiHexDigit);

    /// <summary>
    /// Attempts to read the current commit SHA from Git by executing <c>git rev-parse HEAD</c>.
    /// </summary>
    /// <param name="workingDirectory">Directory used when invoking Git commands for commit resolution.</param>
    /// <param name="sha">When successful, receives the resolved commit SHA.</param>
    /// <returns><see langword="true"/> when a valid SHA is returned; otherwise, <see langword="false"/>.</returns>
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
                CreateNoWindow = true,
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
    /// Attempts to extract a commit SHA suffix from <see cref="AssemblyInformationalVersionAttribute"/> metadata.
    /// </summary>
    /// <param name="sha">When successful, receives the resolved commit SHA.</param>
    /// <returns><see langword="true"/> when informational version metadata contains a valid SHA suffix; otherwise, <see langword="false"/>.</returns>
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
    /// Checks whether the starting directory or any parent directory contains a <c>.git</c> entry.
    /// </summary>
    /// <param name="startDirectory">Directory where upward repository-marker lookup begins.</param>
    /// <returns><see langword="true"/> when a repository marker is found; otherwise, <see langword="false"/>.</returns>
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
