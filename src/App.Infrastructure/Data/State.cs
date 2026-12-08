namespace App.Infrastructure.Data;

internal sealed record State(string? Message, string Method, string File, int Line, HashSet<string> Redacted);
