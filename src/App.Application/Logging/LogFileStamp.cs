namespace App.Application.Logging;

public sealed record LogFileStamp(
    DateOnly Date,
    DateTime CreatedLocal,
    int Sequence,
    string FileName);
