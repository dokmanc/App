using System.Text;
using System.Text.Json;
using Microsoft.VisualBasic.FileIO;
using App.Application.Logging.Flatten;

namespace App.Tests.Logging;

public class JsonFlattenerTests
{
    [Fact]
    public void FlattenWalksNestedObjectsToDottedLeaves()
    {
        using JsonDocument document = JsonDocument.Parse("""
        {
          "a": {
            "b": {
              "c": 1
            }
          },
          "Parameters": "{\"a\":1}"
        }
        """);

        Dictionary<string, string> leaves = JsonFlattener.Flatten(document.RootElement);

        Assert.Equal("1", leaves["a.b.c"]);
        Assert.Equal("{\"a\":1}", leaves["Parameters"]);
        Assert.Equal(2, leaves.Count);
    }

    [Fact]
    public void FlattenUsesACustomSeparatorAndColumnMap()
    {
        using JsonDocument document = JsonDocument.Parse(
            """
            {
              "a": {
                "b": {
                  "c": 1
                },
                "d": "x"
              }
            }
            """);

        JsonFlattenOptions options = new JsonFlattenOptions
        {
            Separator = "_",
            ColumnNames = new Dictionary<string, string> { ["a_b_c"] = "C" }
        };

        Dictionary<string, string> leaves = JsonFlattener.Flatten(document.RootElement, options);

        Assert.Equal("1", leaves["C"]);
        Assert.Equal("x", leaves["a_d"]);
        Assert.False(leaves.ContainsKey("a_b_c"));
    }

    [Fact]
    public void FlattenIndexesArrayLeaves()
    {
        using JsonDocument document = JsonDocument.Parse(
            """
            {
              "items": [
                {
                  "name": "a"
                },
                {
                  "name": "b"
                }
              ]
            }
            """);

        Dictionary<string, string> leaves = JsonFlattener.Flatten(document.RootElement);

        Assert.Equal("a", leaves["items.0.name"]);
        Assert.Equal("b", leaves["items.1.name"]);
    }

    [Fact]
    public async Task ExportWritesTheResponseWithoutSynchronousIo()
    {
        MemoryStream source = new MemoryStream(Encoding.UTF8.GetBytes("""{"Level":"Information"}""" + "\n"));
        AsyncOnlyStream destination = new AsyncOnlyStream();

        await NdjsonCsvExporter.ExportAsync(source, destination);

        Assert.Contains("Level", Encoding.UTF8.GetString(destination.ToArray()), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExportWritesTheUnionHeaderAndEscapesCellsForExcel()
    {
        const int lineCount = 4000;
        StringBuilder builder = new StringBuilder();
        builder.Append("""{"Timestamp":"2026-10-17T00:00:00.0000000Z","RenderedMessage":"first","onlyFirst":"first"}""");
        builder.Append('\n');

        for (int i = 1; i < lineCount - 1; i++)
        {
            if (i == 20)
            {
                builder.Append('\n');
                builder.Append("not-json\n");
                builder.Append("""{"Timestamp":"2026-10-17T00:00:00.0000000Z","RenderedMessage":"say \"hi\", then\r\nnext","Level":"=cmd"}""");
                builder.Append('\n');
                continue;
            }

            builder.Append("""{"Timestamp":"2026-10-17T00:00:00.0000000Z","RenderedMessage":"ok"}""");
            builder.Append('\n');
        }

        builder.Append("""{"Timestamp":"2026-10-17T00:00:00.0000000Z","RenderedMessage":"last","onlyLast":"last"}""");
        builder.Append('\n');

        MemoryStream source = new MemoryStream(Encoding.UTF8.GetBytes(builder.ToString()));
        MemoryStream destination = new MemoryStream();

        await NdjsonCsvExporter.ExportAsync(source, destination, SerilogLogColumns.Page);

        byte[] bytes = destination.ToArray();
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);

        string csv = Encoding.UTF8.GetString(bytes);
        Assert.StartsWith("\uFEFF", csv);
        List<string[]> rows = ParseCsv(csv[1..]);

        Assert.Equal(["Timestamp", "Level", "Message", "onlyFirst", "onlyLast"], rows[0]);

        Dictionary<string, string> first = Row(rows, rows[1]);
        Assert.Equal("first", first["Message"]);
        Assert.Equal("first", first["onlyFirst"]);
        Assert.Equal(string.Empty, first["onlyLast"]);
        Assert.Equal(string.Empty, first["Level"]);

        string[] quoted = rows.Single(row => row[2].Contains("say \"hi\"", StringComparison.Ordinal));
        Dictionary<string, string> quotedRow = Row(rows, quoted);
        Assert.Equal("say \"hi\", then\r\nnext", quotedRow["Message"]);
        Assert.Equal("\t=cmd", quotedRow["Level"]);

        Dictionary<string, string> last = Row(rows, rows[^1]);
        Assert.Equal("last", last["onlyLast"]);
        Assert.Equal(string.Empty, last["onlyFirst"]);
        Assert.Equal(lineCount, rows.Count - 1);
    }

    private sealed class AsyncOnlyStream : Stream
    {
        private readonly MemoryStream inner = new();

        public override bool CanRead => false;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => this.inner.Length;

        public override long Position
        {
            get => this.inner.Position;
            set => throw new NotSupportedException();
        }

        public byte[] ToArray() => this.inner.ToArray();

        public override void Flush() =>
            throw new InvalidOperationException("Synchronous operations are disallowed.");

        public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) =>
            throw new InvalidOperationException("Synchronous operations are disallowed.");

        public override void Write(ReadOnlySpan<byte> buffer) =>
            throw new InvalidOperationException("Synchronous operations are disallowed.");

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            this.inner.Write(buffer.Span);
            return ValueTask.CompletedTask;
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            this.inner.Write(buffer, offset, count);
            return Task.CompletedTask;
        }
    }

    private static Dictionary<string, string> Row(List<string[]> rows, string[] values)
    {
        string[] header = rows[0];
        Dictionary<string, string> row = new Dictionary<string, string>(StringComparer.Ordinal);

        for (int i = 0; i < header.Length; i++)
        {
            row[header[i]] = values[i];
        }

        return row;
    }

    private static List<string[]> ParseCsv(string csv)
    {
        using TextFieldParser parser = new TextFieldParser(new StringReader(csv));
        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;

        List<string[]> rows = new List<string[]>();

        while (!parser.EndOfData)
        {
            rows.Add(parser.ReadFields() ?? []);
        }

        return rows;
    }
}
