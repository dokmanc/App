namespace App.Infrastructure.Data;

/// <summary>
/// Binds configuration that controls where on-disk SQL script files are located.
/// </summary>
public sealed class SqlFileOptions
{
    public const string SectionName = "SqlFiles";

    /// <summary>
    /// Gets or sets the directory used by this sqlfileoptions.
    /// </summary>
    public string Directory { get; set; } = "sql";
}
