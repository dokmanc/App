using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace App.Infrastructure.Data;

/// <summary>
/// Loads SQL scripts from disk with filename validation and in-memory caching to avoid repeated file reads.
/// </summary>
public sealed class FileSqlScriptReader : ISqlScriptReader
{
    private static readonly Regex namePattern = new("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant);

    private readonly SqlFileOptions sqlFileOptions;
    private readonly ConcurrentDictionary<string, CachedScript> cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSqlScriptReader"/> class.
    /// </summary>
    public FileSqlScriptReader(IOptions<SqlFileOptions> options)
    {
        this.sqlFileOptions = options.Value;
    }

    /// <summary>
    /// Reads and caches SQL script text for the requested store and script name.
    /// </summary>
    /// <param name="storeName">The store name parameter.</param>
    /// <param name="scriptName">The script name parameter.</param>
    /// <returns>The value produced by the operation.</returns>
    public string Read(string storeName, string scriptName)
    {
        if (!namePattern.IsMatch(storeName) || !namePattern.IsMatch(scriptName))
        {
            throw new InvalidOperationException(
                $"SQL script '{storeName}/{scriptName}' is not a valid store or file name.");
        }

        string path = Path.GetFullPath(Path.Combine(this.sqlFileOptions.Directory, storeName, scriptName + ".sql"));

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

    private sealed record CachedScript(DateTime LastWriteUtc, string Text);
}
