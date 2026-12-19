namespace App.Application.Logs;

/// <summary>
/// Represents a definition.
/// </summary>
/// <param name="QueryName">The query name supplied to the operation.</param>
/// <param name="Label">The label supplied to the operation.</param>
public sealed record Definition(string QueryName, string Label);
