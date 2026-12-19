namespace App.Infrastructure.Data;

/// <summary>
/// Defines the contract for sql script reader.
/// </summary>
public interface ISqlScriptReader
{
    /// <summary>
    /// Reads and caches the SQL for <paramref name="storeName"/> and <paramref name="scriptName"/>.
    /// <paramref name="storeName"/> is one folder. <paramref name="scriptName"/> is the path under that
    /// folder, such as <c>RateList</c> or <c>Rates/RateList</c>. The <c>.sql</c> extension is added here.
    /// </summary>
    /// <param name="storeName">The database store folder. One path segment.</param>
    /// <param name="scriptName">The script path under that store, such as <c>RateList</c> or <c>Rates/RateList</c>. The <c>.sql</c> extension is added by the reader.</param>
    /// <returns>The script text.</returns>
    string Read(string storeName, string scriptName);
}
