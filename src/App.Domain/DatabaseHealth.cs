namespace App.Domain;

/// <summary>
/// Represents a database health.
/// </summary>
/// <param name="Store">The store supplied to the operation.</param>
/// <param name="Provider">The provider supplied to the operation.</param>
/// <param name="IsReachable">The is reachable supplied to the operation.</param>
/// <param name="CheckedAt">The checked at supplied to the operation.</param>
/// <param name="Message">Rendered log message.</param>
public sealed record DatabaseHealth(
    string Store,
    string Provider,
    bool IsReachable,
    DateTimeOffset CheckedAt,
    string Message);
