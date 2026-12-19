using App.Application.Logging;

namespace App.Tests.Logging;

/// <summary>
/// Tests log file names behavior.
/// </summary>
public class LogFileNamesTests
{
    /// <summary>
    /// Verifies <c>CreateOmitsSequenceWhenItIsZero</c> behavior.
    /// </summary>
    [Fact]
    public void CreateOmitsSequenceWhenItIsZero()
    {
        DateTime createdLocal = new(2026, 10, 10, 17, 39, 45, DateTimeKind.Local);

        string fileName = LogFileNames.Create(createdLocal);

        Assert.Equal("20261010-1739.log.json", fileName);
    }

    /// <summary>
    /// Verifies <c>CreateAppendsAThreeDigitSequence</c> behavior.
    /// </summary>
    [Fact]
    public void CreateAppendsAThreeDigitSequence()
    {
        DateTime createdLocal = new(2026, 10, 10, 17, 39, 45, DateTimeKind.Local);

        string fileName = LogFileNames.Create(createdLocal, 7);

        Assert.Equal("20261010-1739-7.log.json", fileName);
    }

    /// <summary>
    /// Verifies <c>TryParseReadsAStampedName</c> behavior.
    /// </summary>
    [Fact]
    public void TryParseReadsAStampedName()
    {
        bool parsed = LogFileNames.TryParse("20261010-1739.log.json", out LogFileStamp stamp);

        Assert.True(parsed);
        Assert.Equal(new DateTime(2026, 10, 10, 17, 39, 0), stamp.CreatedLocal);
        Assert.Equal(0, stamp.Sequence);
        Assert.Equal("20261010-1739.log.json", stamp.FileName);
    }

    /// <summary>
    /// Verifies <c>TryParseReadsASequence</c> behavior.
    /// </summary>
    [Fact]
    public void TryParseReadsASequence()
    {
        bool parsed = LogFileNames.TryParse("20261010-1739-007.log.json", out LogFileStamp stamp);

        Assert.True(parsed);
        Assert.Equal(7, stamp.Sequence);
        Assert.Equal(new DateTime(2026, 10, 10, 17, 39, 0), stamp.CreatedLocal);
    }

    /// <summary>
    /// Verifies <c>CreateThenTryParseRoundTripsTheMinuteAndSequence</c> behavior.
    /// </summary>
    [Fact]
    public void CreateThenTryParseRoundTripsTheMinuteAndSequence()
    {
        DateTime createdLocal = new(2026, 10, 10, 17, 39, 45, DateTimeKind.Local);
        string fileName = LogFileNames.Create(createdLocal, 7);

        bool parsed = LogFileNames.TryParse(fileName, out LogFileStamp stamp);

        Assert.True(parsed);
        Assert.Equal(new DateTime(2026, 10, 10, 17, 39, 0), stamp.CreatedLocal);
        Assert.Equal(7, stamp.Sequence);
    }

    /// <summary>
    /// Verifies <c>TryParseRejectsNamesThatAreNotLogFiles</c> behavior.
    /// </summary>
    /// <param name="fileName">Name of the file to read or process.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("notes.txt")]
    [InlineData("2026-10-10.log.json.bak")]
    [InlineData("2026-13-10.log.json")]
    [InlineData("20261010.log.json")]
    [InlineData("20261340-0000.log.json")]
    [InlineData("20261010-2560.log.json")]
    [InlineData("20261010-1739-abc.log.json")]
    [InlineData("20261010-1739-001-9.log.json")]
    public void TryParseRejectsNamesThatAreNotLogFiles(string? fileName)
    {
        Assert.False(LogFileNames.TryParse(fileName, out LogFileStamp _));
    }
}
