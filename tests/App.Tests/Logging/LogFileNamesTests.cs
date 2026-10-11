using App.Application.Logging;

namespace App.Tests.Logging;

public class LogFileNamesTests
{
    [Fact]
    public void CreateOmitsSequenceWhenItIsZero()
    {
        DateTime createdLocal = new(2026, 10, 10, 17, 39, 45, DateTimeKind.Local);

        string fileName = LogFileNames.Create(createdLocal);

        Assert.Equal("20261010-1739.log.csv", fileName);
    }

    [Fact]
    public void CreateAppendsAThreeDigitSequence()
    {
        DateTime createdLocal = new(2026, 10, 10, 17, 39, 45, DateTimeKind.Local);

        string fileName = LogFileNames.Create(createdLocal, 7);

        Assert.Equal("20261010-1739-7.log.csv", fileName);
    }

    [Fact]
    public void TryParseReadsALegacyDateName()
    {
        bool parsed = LogFileNames.TryParse("2026-10-10.log.csv", out LogFileStamp stamp);

        Assert.True(parsed);
        Assert.Equal(new DateOnly(2026, 10, 10), stamp.Date);
        Assert.Equal(new DateTime(2026, 10, 10, 0, 0, 0), stamp.CreatedLocal);
        Assert.Equal(0, stamp.Sequence);
        Assert.Equal("2026-10-10.log.csv", stamp.FileName);
    }

    [Fact]
    public void TryParseReadsAStampedName()
    {
        bool parsed = LogFileNames.TryParse("20261010-1739.log.csv", out LogFileStamp stamp);

        Assert.True(parsed);
        Assert.Equal(new DateOnly(2026, 10, 10), stamp.Date);
        Assert.Equal(new DateTime(2026, 10, 10, 17, 39, 0), stamp.CreatedLocal);
        Assert.Equal(0, stamp.Sequence);
        Assert.Equal("20261010-1739.log.csv", stamp.FileName);
    }

    [Fact]
    public void TryParseReadsASequence()
    {
        bool parsed = LogFileNames.TryParse("20261010-1739-007.log.csv", out LogFileStamp stamp);

        Assert.True(parsed);
        Assert.Equal(7, stamp.Sequence);
        Assert.Equal(new DateTime(2026, 10, 10, 17, 39, 0), stamp.CreatedLocal);
    }

    [Fact]
    public void TryParseUsesTheFileNameFromAPath()
    {
        string path = Path.Combine("logs", "2026-10-10.log.csv");

        bool parsed = LogFileNames.TryParse(path, out LogFileStamp stamp);

        Assert.True(parsed);
        Assert.Equal("2026-10-10.log.csv", stamp.FileName);
        Assert.Equal(new DateOnly(2026, 10, 10), stamp.Date);
    }

    [Fact]
    public void TryParseAcceptsASuffixInAnyCase()
    {
        bool parsed = LogFileNames.TryParse("2026-10-10.LOG.CSV", out DateOnly date);

        Assert.True(parsed);
        Assert.Equal(new DateOnly(2026, 10, 10), date);
    }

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

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("notes.txt")]
    [InlineData("2026-10-10.log.csv.bak")]
    [InlineData("2026-13-10.log.csv")]
    [InlineData("20261010.log.csv")]
    [InlineData("20261340-0000.log.csv")]
    [InlineData("20261010-2560.log.csv")]
    [InlineData("20261010-1739-abc.log.csv")]
    [InlineData("20261010-1739-001-9.log.csv")]
    public void TryParseRejectsNamesThatAreNotLogFiles(string? fileName)
    {
        Assert.False(LogFileNames.TryParse(fileName, out LogFileStamp _));
        Assert.False(LogFileNames.TryParse(fileName, out DateOnly date));
        Assert.Equal(default, date);
    }
}
