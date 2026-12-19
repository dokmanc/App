namespace App.Infrastructure.Data;

/// <summary>
/// Declares canonical SQL script names used by repositories to load command text from script storage.
/// </summary>
public static class SqlScripts
{
    /// <summary>
    /// The health probe.
    /// </summary>
    public const string HealthProbe = "HealthProbe";

    /// <summary>
    /// The rate list.
    /// </summary>
    public const string RateList = "RateList";

    /// <summary>
    /// The rate find.
    /// </summary>
    public const string RateFind = "RateFind";

    /// <summary>
    /// The rate count.
    /// </summary>
    public const string RateCount = "RateCount";

    /// <summary>
    /// The rate insert.
    /// </summary>
    public const string RateInsert = "RateInsert";

    /// <summary>
    /// The rate update.
    /// </summary>
    public const string RateUpdate = "RateUpdate";

    /// <summary>
    /// The rate delete.
    /// </summary>
    public const string RateDelete = "RateDelete";
}
