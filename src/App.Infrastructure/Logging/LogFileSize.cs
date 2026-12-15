namespace App.Infrastructure.Logging;

internal sealed record LogFileSize(
    string Path,
    string FileName,
    long Length,
    DateTime CreatedLocal,
    int Sequence);
