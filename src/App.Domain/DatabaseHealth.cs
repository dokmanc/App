namespace App.Domain;

public sealed record DatabaseHealth(
    string Store,
    string Provider,
    bool IsReachable,
    DateTimeOffset CheckedAt,
    string Message);
