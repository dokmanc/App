namespace App.Infrastructure.Data;

internal sealed record State(string? Message, HashSet<string> Redacted);
