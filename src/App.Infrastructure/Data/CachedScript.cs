namespace App.Infrastructure.Data;

internal sealed record CachedScript(DateTime LastWriteUtc, string Text);
