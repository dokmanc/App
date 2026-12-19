namespace App.Application.Logging;

/// <summary>
/// Represents a log file dto.
/// </summary>
/// <param name="CreatedLocal">The created local supplied to the operation.</param>
/// <param name="Sequence">The sequence supplied to the operation.</param>
/// <param name="FileName">The file name supplied to the operation.</param>
public sealed record LogFileDto(
    DateTime CreatedLocal,
    int Sequence,
    string FileName);
