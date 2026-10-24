using System.Runtime.CompilerServices;
using App.Application.Logging;

namespace App.Tests.Logging;

public class ExceptionSiteTests
{
    [Fact]
    public void PointsAtTheThrowRatherThanTheCatch()
    {
        Exception exception = CatchFromRaise();

        bool captured = ExceptionSite.TryCapture(exception, out string method, out string file, out int line);

        Assert.True(captured);
        Assert.Equal(nameof(Raise), method);
        Assert.EndsWith("ExceptionSiteTests.cs", file);
        Assert.True(line > 0);
    }

    [Fact]
    public async Task PointsAtTheAsyncMethodThatThrew()
    {
        Exception exception = await CatchFromRaiseAsync();

        bool captured = ExceptionSite.TryCapture(exception, out string method, out string file, out int line);

        Assert.True(captured);
        Assert.Equal(nameof(RaiseAsync), method);
        Assert.EndsWith("ExceptionSiteTests.cs", file);
        Assert.True(line > 0);
    }

    private static Exception CatchFromRaise()
    {
        try
        {
            Raise();
            return new InvalidOperationException("Raise returned.");
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    private static async Task<Exception> CatchFromRaiseAsync()
    {
        try
        {
            await RaiseAsync();
            return new InvalidOperationException("RaiseAsync returned.");
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Raise()
    {
        throw new InvalidOperationException("boom");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task RaiseAsync()
    {
        await Task.Yield();
        throw new InvalidOperationException("boom");
    }
}
