namespace App.Application.Logging;

public sealed record LogFileDto(
    DateTime CreatedLocal,
    int Sequence,
    string FileName);
