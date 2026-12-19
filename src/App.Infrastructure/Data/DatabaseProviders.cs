namespace App.Infrastructure.Data;

/// <summary>
/// Contains provider identifiers used to bind configured stores to concrete connection-factory implementations.
/// </summary>
public static class DatabaseProviders
{
    /// <summary>
    /// The oracle.
    /// </summary>
    public const string Oracle = "Oracle";

    /// <summary>
    /// The sql client.
    /// </summary>
    public const string SqlClient = "SqlClient";
}
