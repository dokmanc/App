namespace RazorApp.Domain;

public sealed record DatabaseHealth(bool IsReachable, DateTimeOffset CheckedAt, string Message);
