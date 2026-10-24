namespace App.Web.Logging;

/// <summary>
/// Carries build metadata exposed to administrative pages and diagnostics output.
/// </summary>
public sealed class BuildInfo
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BuildInfo"/> class.
    /// </summary>
    public BuildInfo(string? commit, DateTimeOffset? lastBuildUtc)
    {
        Commit = commit;
        LastBuildUtc = lastBuildUtc;
    }

    /// <summary>
    /// Gets the commit produced by this build information.
    /// </summary>
    public string? Commit { get; }

    /// <summary>
    /// Gets the lastbuildutc produced by this build information.
    /// </summary>
    public DateTimeOffset? LastBuildUtc { get; }
}
