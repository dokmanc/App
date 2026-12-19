namespace App.Tests.Logging;

/// <summary>
/// Represents a null scope.
/// </summary>
internal sealed class NullScope : IDisposable
{
    /// <summary>
    /// The instance.
    /// </summary>
    public static readonly NullScope Instance = new();

    /// <summary>
    /// Releases the resources used by this instance.
    /// </summary>
    public void Dispose()
    {
    }
}
