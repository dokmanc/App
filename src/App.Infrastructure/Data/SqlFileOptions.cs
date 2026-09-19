namespace App.Infrastructure.Data;

public sealed class SqlFileOptions
{
    public const string SectionName = "SqlFiles";

    public string Directory { get; set; } = "sql";
}
