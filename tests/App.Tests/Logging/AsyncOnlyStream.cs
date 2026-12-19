namespace App.Tests.Logging;

/// <summary>
/// Represents an async only stream.
/// </summary>
internal sealed class AsyncOnlyStream : Stream
{
    private readonly MemoryStream inner = new();

    /// <summary>
    /// Gets a value indicating whether this value can read.
    /// </summary>
    public override bool CanRead => false;

    /// <summary>
    /// Gets a value indicating whether this value can seek.
    /// </summary>
    public override bool CanSeek => false;

    /// <summary>
    /// Gets a value indicating whether this value can write.
    /// </summary>
    public override bool CanWrite => true;

    /// <summary>
    /// Gets the length.
    /// </summary>
    public override long Length => this.inner.Length;

    /// <summary>
    /// Gets or sets the position.
    /// </summary>
    public override long Position
    {
        get => this.inner.Position;
        set => throw new NotSupportedException();
    }

    /// <summary>
    /// Runs to array.
    /// </summary>
    /// <returns>The result of to array.</returns>
    public byte[] ToArray() => this.inner.ToArray();

    /// <inheritdoc/>
    public override void Flush() =>
        throw new InvalidOperationException("Synchronous operations are disallowed.");

    /// <inheritdoc/>
    public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) =>
        throw new InvalidOperationException("Synchronous operations are disallowed.");

    /// <inheritdoc/>
    public override void Write(ReadOnlySpan<byte> buffer) =>
        throw new InvalidOperationException("Synchronous operations are disallowed.");

    /// <inheritdoc/>
    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        this.inner.Write(buffer.Span);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        this.inner.Write(buffer, offset, count);
        return Task.CompletedTask;
    }
}
