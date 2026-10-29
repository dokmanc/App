using App.Infrastructure.Data;
using Microsoft.Extensions.Options;

namespace App.Tests.Data;

public class FileSqlScriptReaderTests
{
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

            SqlFileOptions sqlFileOptions = new SqlFileOptions { Directory = root };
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

            FileSqlScriptReader reader = new(Options.Create(new SqlFileOptions { Directory = root }));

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
