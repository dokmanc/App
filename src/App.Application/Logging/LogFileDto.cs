namespace App.Application.Logging;

public sealed record LogFileDto(
    DateOnly Date,
    DateTime CreatedLocal,
    int Sequence,
    string FileName);
