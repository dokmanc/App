namespace App.Application.Logging;

/// <summary>
/// The page that handled the request.
/// </summary>
/// <param name="ActionId">The action id supplied to the operation.</param>
/// <param name="ActionName">The action name supplied to the operation.</param>
/// <param name="RequestPath">The request path supplied to the operation.</param>
public sealed record RequestRoute(
    string? ActionId,
    string? ActionName,
    string? RequestPath);
