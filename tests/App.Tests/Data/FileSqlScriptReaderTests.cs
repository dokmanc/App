using App.Infrastructure.Data;
using Microsoft.Extensions.Options;

namespace App.Tests.Data;

/// <summary>
/// Tests file sql script reader behavior.
/// </summary>
public class FileSqlScriptReaderTests
{
    /// <summary>
    /// Verifies that loads script text from disk and caches it.
    /// </summary>
    [Fact]
    public void Read_LoadsScriptTextFromDiskAndCachesIt()
    {
        string root = Path.Combine(Path.GetTempPath(), "sql-reader-" + Guid.NewGuid().ToString("N"));
        string store = Path.Combine(root, "sales");
        Directory.CreateDirectory(store);

        try
        {
            string path = Path.Combine(store, "GetRate.sql");
            const string original = "select * from rate;";
            File.WriteAllText(path, original);

            SqlFileOptions sqlFileOptions = new() { Directory = root };
            FileSqlScriptReader reader = new(Options.Create(sqlFileOptions));

            string first = reader.Read("sales", "GetRate");
            string second = reader.Read("sales", "GetRate");

            Assert.Equal(original, first);
            Assert.Equal(first, second);

            File.WriteAllText(path, "select 1;");
            File.SetLastWriteTimeUtc(path, File.GetLastWriteTimeUtc(path).AddSeconds(1));
            string reloaded = reader.Read("sales", "GetRate");

            Assert.Equal("select 1;", reloaded);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// Verifies that <c>Read</c> rejects invalid names.
    /// </summary>
    [Fact]
    public void Read_RejectsInvalidNames()
    {
        FileSqlScriptReader reader = new(Options.Create(new SqlFileOptions { Directory = Path.GetTempPath() }));

        Assert.Throws<InvalidOperationException>(() => reader.Read("bad/path", "GetRate"));
        Assert.Throws<InvalidOperationException>(() => reader.Read("sales", "GetRate;drop table"));
        Assert.Throws<InvalidOperationException>(() => reader.Read("sales", "../GetRate"));
        Assert.Throws<InvalidOperationException>(() => reader.Read("sales", "Rates/../GetRate"));
        Assert.Throws<InvalidOperationException>(() => reader.Read("sales", "Rates/"));
    }

    /// <summary>
    /// Verifies that a SQL script in a nested subfolder is loaded when the script path uses either forward slashes or
    /// backslashes.
    /// </summary>
    /// <remarks>Creates a temporary directory structure under the configured root, writes a .sql file, and
    /// confirms both path separator styles resolve to the same script content.</remarks>
    [Fact]
    public void Read_LoadsScriptFromSubfolder()
    {
        string root = Path.Combine(Path.GetTempPath(), "sql-reader-nested-" + Guid.NewGuid().ToString("N"));
        string folder = Path.Combine(root, "sales", "Rates");
        Directory.CreateDirectory(folder);

        try
        {
            const string original = "select * from rate;";
            File.WriteAllText(Path.Combine(folder, "GetRate.sql"), original);

            SqlFileOptions sqlFileOptions = new() { Directory = root };
            IOptions<SqlFileOptions> iOptions = Options.Create(sqlFileOptions);
            FileSqlScriptReader reader = new(iOptions);

            string forwardSlash = reader.Read("sales", "Rates/GetRate");
            string backslash = reader.Read("sales", "Rates\\GetRate");

            Assert.Equal(original, forwardSlash);
            Assert.Equal(original, backslash);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// Verifies that <c>Read</c> throws when script file is missing.
    /// </summary>
    [Fact]
    public void Read_ThrowsWhenScriptFileIsMissing()
    {
        string root = Path.Combine(Path.GetTempPath(), "sql-reader-missing-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            FileSqlScriptReader reader = new(Options.Create(new SqlFileOptions { Directory = root }));

            FileNotFoundException ex = Assert.Throws<FileNotFoundException>(() => reader.Read("sales", "MissingScript"));
            Assert.Contains("MissingScript.sql", ex.FileName, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
