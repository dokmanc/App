namespace App.Infrastructure.Data;

/// <summary>
/// Contains provider identifiers used to bind configured stores to concrete connection-factory implementations.
/// </summary>
public static class DatabaseProviders
{
    public const string Oracle = "Oracle";

    public const string SqlClient = "SqlClient";
}
