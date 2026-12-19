namespace App.Infrastructure.Data;

/// <summary>
/// Binds configuration that controls where on-disk SQL script files are located.
/// </summary>
public sealed class SqlFileOptions
{
    /// <summary>
    /// The section name.
    /// </summary>
    public const string SectionName = "SqlFiles";

    /// <summary>
    /// Gets or sets the configured directory value.
    /// </summary>
    public string Directory { get; set; } = "sql";
}
