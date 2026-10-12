namespace App.Application.Logging;

public sealed record LogFileStamp(
    DateTime CreatedLocal,
    int Sequence,
    string FileName);
