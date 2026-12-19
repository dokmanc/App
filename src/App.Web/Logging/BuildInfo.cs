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
    /// Gets the source-control commit identifier used by this component.
    /// </summary>
    public string? Commit { get; }

    /// <summary>
    /// Gets the timestamp of the last known build in UTC used by this component.
    /// </summary>
    public DateTimeOffset? LastBuildUtc { get; }
}
