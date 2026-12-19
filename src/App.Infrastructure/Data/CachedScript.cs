namespace App.Infrastructure.Data;

/// <summary>
/// Represents a cached script.
/// </summary>
/// <param name="LastWriteUtc">The last write utc supplied to the operation.</param>
/// <param name="Text">The text supplied to the operation.</param>
internal sealed record CachedScript(DateTime LastWriteUtc, string Text);
