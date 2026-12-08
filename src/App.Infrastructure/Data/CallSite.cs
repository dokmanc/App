namespace App.Infrastructure.Data;

internal readonly record struct CallSite(string Method, string File, int Line);
