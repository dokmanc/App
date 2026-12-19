namespace App.Infrastructure.Logging;

/// <summary>
/// Represents a log file size.
/// </summary>
/// <param name="Path">The path supplied to the operation.</param>
/// <param name="FileName">The file name supplied to the operation.</param>
/// <param name="Length">The length supplied to the operation.</param>
/// <param name="CreatedLocal">The created local supplied to the operation.</param>
/// <param name="Sequence">The sequence supplied to the operation.</param>
internal sealed record LogFileSize(
    string Path,
    string FileName,
    long Length,
    DateTime CreatedLocal,
    int Sequence);
