namespace App.Application.Logging;

/// <summary>
/// The page that handled the request.
/// </summary>
public sealed record RequestRoute(
    string? ActionId,
    string? ActionName,
    string? RequestPath);
