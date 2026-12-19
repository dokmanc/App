namespace App.Tests.Rates;

/// <summary>
/// Represents a fixed time provider.
/// </summary>
/// <param name="now">The now supplied to the operation.</param>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    /// <inheritdoc/>
    public override DateTimeOffset GetUtcNow() => now;
}
