namespace RazorApp.Domain;

/// <summary>
/// A rate as it was read, paired with the version it was read at. Edit forms
/// load a snapshot so the version can be checked when they post back.
/// </summary>
public sealed record RateSnapshot(Rate Rate, RateVersion Version);
