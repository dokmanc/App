namespace App.Application.Abstractions;

/// <summary>
/// Centralizes canonical keys used to resolve named database stores from dependency injection.
/// </summary>
public static class DatabaseStores
{
    /// <summary>
    /// The fds.
    /// </summary>
    public const string Fds = "FDS";

    /// <summary>
    /// The safer.
    /// </summary>
    public const string Safer = "Safer";
}
