namespace App.Web.Logging;

public sealed class BuildInfo
{
    public BuildInfo(string? commit, DateTimeOffset? lastBuildUtc)
    {
        Commit = commit;
        LastBuildUtc = lastBuildUtc;
    }

    public string? Commit { get; }

    public DateTimeOffset? LastBuildUtc { get; }
}
