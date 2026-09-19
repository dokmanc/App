using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace App.Infrastructure.Data;

public sealed class FileSqlScriptReader : ISqlScriptReader
{
    private static readonly Regex NamePattern = new("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant);

    private readonly SqlFileOptions _options;
    private readonly ConcurrentDictionary<string, CachedScript> _cache = new(StringComparer.OrdinalIgnoreCase);

    public FileSqlScriptReader(IOptions<SqlFileOptions> options)
    {
        _options = options.Value;
    }

    public string Read(string storeName, string scriptName)
    {
        if (!NamePattern.IsMatch(storeName) || !NamePattern.IsMatch(scriptName))
        {
            throw new InvalidOperationException(
                $"SQL script '{storeName}/{scriptName}' is not a valid store or file name.");
        }

        var path = Path.GetFullPath(Path.Combine(_options.Directory, storeName, scriptName + ".sql"));
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"SQL script not found: {path}", path);
        }

        var lastWrite = File.GetLastWriteTimeUtc(path);
        if (_cache.TryGetValue(path, out var cached) && cached.LastWriteUtc == lastWrite)
        {
            return cached.Text;
        }

        var text = File.ReadAllText(path);
        _cache[path] = new CachedScript(lastWrite, text);
        return text;
    }

    private sealed record CachedScript(DateTime LastWriteUtc, string Text);
}
