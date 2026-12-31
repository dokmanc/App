namespace App.Web.Logging;

/// <summary>
/// Carries build metadata exposed to administrative pages and diagnostics output.
/// </summary>
public sealed class BuildInfo
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BuildInfo"/> class.
    /// </summary>
    /// <param name="commit">The commit supplied to the operation.</param>
    /// <param name="lastBuildUtc">The last build utc supplied to the operation.</param>
    public BuildInfo(string? commit, DateTimeOffset? lastBuildUtc)
    {
        this.Commit = commit;
        this.LastBuildUtc = lastBuildUtc;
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
