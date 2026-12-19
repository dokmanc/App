using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace App.Infrastructure.Data;

/// <summary>
/// Loads SQL scripts from disk with filename validation and in-memory caching to avoid repeated file reads.
/// </summary>
public sealed partial class FileSqlScriptReader : ISqlScriptReader
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FileSqlScriptReader"/> class.
    /// </summary>
    /// <param name="options">The options supplied to the operation.</param>
    public FileSqlScriptReader(IOptions<SqlFileOptions> options)
    {
        this.sqlFileOptions = options.Value;
    }

    /// <inheritdoc />
    public string Read(string storeName, string scriptName)
    {
        if (!NamePattern().IsMatch(storeName) || !TryGetScriptSegments(scriptName, out string[] segments))
        {
            throw new InvalidOperationException(
                $"SQL script '{storeName}/{scriptName}' is not a valid store or file name.");
        }

        string storeDirectory = Path.GetFullPath(Path.Combine(this.sqlFileOptions.Directory, storeName));
        string path = Path.GetFullPath(Path.Combine(storeDirectory, Path.Combine(segments) + ".sql"));

        string storePrefix = storeDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        if (!path.StartsWith(storePrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"SQL script '{storeName}/{scriptName}' is not a valid store or file name.");
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"SQL script not found: {path}", path);
        }

        DateTime lastWrite = File.GetLastWriteTimeUtc(path);

        if (this.cache.TryGetValue(path, out CachedScript? cached) && cached.LastWriteUtc == lastWrite)
        {
            return cached.Text;
        }

        string text = File.ReadAllText(path);
        this.cache[path] = new CachedScript(lastWrite, text);
        return text;
    }

    private readonly SqlFileOptions sqlFileOptions;
    private readonly ConcurrentDictionary<string, CachedScript> cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Matches names composed only of ASCII letters, digits, underscores (_), and hyphens (-).
    /// </summary>
    /// <remarks>Uses start and end anchors to require the entire input to match and applies culture-invariant
    /// comparison behavior.</remarks>
    [GeneratedRegex("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex NamePattern();

    /// <summary>
    /// Splits a script path into folder segments. Each segment must be a single file or folder name.
    /// </summary>
    private static bool TryGetScriptSegments(string scriptName, out string[] segments)
    {
        segments = scriptName.Split(['/', '\\'], StringSplitOptions.None);

        foreach (string segment in segments)
        {
            if (!NamePattern().IsMatch(segment))
            {
                return false;
            }
        }

        return segments.Length > 0;
    }
}
