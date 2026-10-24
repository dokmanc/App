namespace App.Infrastructure.Data;

/// <summary>
/// Declares canonical SQL script names used by repositories to load command text from script storage.
/// </summary>
public static class SqlScripts
{
    public const string HealthProbe = "HealthProbe";

    public const string RateList = "RateList";

    public const string RateFind = "RateFind";

    public const string RateCount = "RateCount";

    public const string RateInsert = "RateInsert";

    public const string RateUpdate = "RateUpdate";

    public const string RateDelete = "RateDelete";
}
