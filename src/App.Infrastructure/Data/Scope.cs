namespace App.Infrastructure.Data;

internal sealed class Scope(State? previous) : IDisposable
{
    public void Dispose() => SqlLog.Restore(previous);
}
