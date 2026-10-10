---
name: Log directory duplication
overview: "The log-directory suggestion is partly right: the rooted-vs-relative resolution really is done twice, but the two copies are not identical, and that has nothing to do with the Cursor/VS Code “Now listening on” match."
todos: []
isProject: false
---

# Log directory resolution is duplicated

Suggestion 1 in [Documentation/possible-changes.md](Documentation/possible-changes.md) is about this block in [src/App.Web/Program.cs](src/App.Web/Program.cs):

```30:34:src/App.Web/Program.cs
        var logDirectory = Path.IsPathRooted(logDirectorySetting)
            ? logDirectorySetting
            : Path.Combine(context.HostingEnvironment.ContentRootPath, logDirectorySetting);

        Directory.CreateDirectory(logDirectory);
```

That path rule is repeated. The same “if it is not already absolute, join it to the content root” decision also runs when options are finalized in [src/App.Infrastructure/DependencyInjection.cs](src/App.Infrastructure/DependencyInjection.cs):

```17:22:src/App.Infrastructure/DependencyInjection.cs
        services.PostConfigure<LogFileOptions>(options =>
        {
            if (!Path.IsPathRooted(options.Directory))
            {
                options.Directory = Path.GetFullPath(Path.Combine(contentRootPath, options.Directory));
            }
        });
```

Both default to `logs` ([LogFileOptions.Directory](src/App.Infrastructure/Logging/LogFileOptions.cs) and the `?? "logs"` fallback in `Program.cs`). Both use the web app content root. For a normal `logs` setting they land on the same folder.

They are not the same code:

- `Program.cs` reads the raw `LogFiles:Directory` setting, uses `Path.Combine` only, and creates the folder. That path is what Serilog and `LogFileRoller` write to. This callback runs while the host is building, before `IOptions<LogFileOptions>` is a convenient source, which is why it does not just read the options object.
- `PostConfigure` rewrites `LogFileOptions.Directory` with `Path.GetFullPath`, and does not create the folder. Retention ([Program.cs](src/App.Web/Program.cs) lines 67–72), the log viewer, and `CsvLogReader` all use that options path.

`SqlFileOptions` in the same file uses the same rooted-path shape, but it joins onto `AppContext.BaseDirectory`, so it is a similar pattern with a different root, not a third copy of the log-directory rule.

A helper would only be worth it to stop those two log paths from drifting (`GetFullPath` vs plain `Combine`). No change is required for correctness with the current `logs` setting.

## The launch.json match is a different issue

The text in [.vscode/launch.json](.vscode/launch.json) is the full phrase, not a separate `"ow listening on"` search:

```14:17:.vscode/launch.json
      "serverReadyAction": {
        "action": "openExternally",
        "pattern": "Now listening on:\\s+(https?://\\S+)",
```

Kestrel’s own “Now listening on” line is not a reliable match here. Serilog’s console sink uses `AnsiConsoleTheme.Code`, and the debug adapter matches the raw terminal stream. ANSI color codes in that stream keep the pattern from seeing a plain `Now listening on: http://...` line, which is why F5 was not opening the URL.

The plain write in [src/App.Web/Program.cs](src/App.Web/Program.cs) is the workaround, and it is independent of the log-directory logic:

```100:102:src/App.Web/Program.cs
            Log.Information("Web host ready at {Url}", url);
            // Uncolored stdout so Cursor F5 can match serverReadyAction in Launch.json (Serilog ANSI is stripped in the UI only).
            Console.Out.WriteLine($"Now listening on: {url}");
```

Suggestion 3 in the same doc treats that second write as redundant. Removing it would bring the F5 detection failure back. Leave that line as it is.
