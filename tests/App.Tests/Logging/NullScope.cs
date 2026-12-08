using Microsoft.Extensions.Logging;

namespace App.Tests.Logging;

internal sealed class NullScope : IDisposable
{
    public static readonly NullScope Instance = new();

    public void Dispose()
    {
    }
}
