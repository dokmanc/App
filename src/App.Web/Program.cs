using Microsoft.Extensions.Options;
using App.Application;
using App.Application.Logging;
using App.Infrastructure;
using App.Infrastructure.Logging;
using App.Web.Logging;
using Serilog;
using Serilog.Sinks.SystemConsole.Themes;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    var minimumLevelSwitch = LoggingLevelControl.CreateSwitch(builder.Configuration);
    builder.Services.AddSingleton(minimumLevelSwitch);

    var buildInfo = new BuildInfo(
        CommitSha.Resolve(builder.Environment.ContentRootPath),
        SolutionBuildStamp.Resolve(builder.Environment.ContentRootPath));
    builder.Services.AddSingleton(buildInfo);

    builder.Host.UseSerilog((context, services, loggerConfiguration) =>
    {
        var logDirectorySetting = context.Configuration[$"{LogFileOptions.SectionName}:Directory"] ?? "logs";
        
        var logDirectory = Path.IsPathRooted(logDirectorySetting)
            ? logDirectorySetting
            : Path.Combine(context.HostingEnvironment.ContentRootPath, logDirectorySetting);

        Directory.CreateDirectory(logDirectory);

        loggerConfiguration
            .ReadFrom.Configuration(context.Configuration)
            .MinimumLevel.ControlledBy(minimumLevelSwitch)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Commit", buildInfo.Commit ?? "")
            .WriteTo.Console(theme: AnsiConsoleTheme.Code)
            .WriteTo.Map(
                keySelector: logEvent => DateOnly.FromDateTime(logEvent.Timestamp.LocalDateTime),
                configure: (date, writeTo) => writeTo.File(
                    formatter: new CsvTextFormatter(),
                    path: Path.Combine(logDirectory, LogFileNames.Create(date)),
                    shared: true),
                sinkMapCountLimit: 1);
    });

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration, builder.Environment.ContentRootPath);
    builder.Services.AddRazorPages();

    var app = builder.Build();

    Log.Information("Starting web host");

    LogFileOptions? logFileOptions = app.Services.GetRequiredService<IOptions<LogFileOptions>>().Value;

    LogFileRetention.DeleteExpired(
        logFileOptions.Directory,
        logFileOptions.RetainedDays,
        app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(LogFileRetention)));

    app.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.Register(() =>
    {
        Log.Information("Stopping web host");
    });

    //Log.Warning("Sample Warning");
    //Log.Error("Sample Warning");
    
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error");
        app.UseHsts();
    }

    app.UseLogCorrelation();
    app.UseSerilogRequestLogging();
    app.UseHttpsRedirection();
    app.UseRouting();
    app.UseAuthorization();
    app.MapStaticAssets();
    app.MapRazorPages().WithStaticAssets();

    app.Lifetime.ApplicationStarted.Register(() =>
    {
        foreach (var url in app.Urls)
        {
            Log.Information("Web host ready at {Url}", url);
            // Uncolored stdout so Cursor F5 can match serverReadyAction in Launch.json (Serilog ANSI is stripped in the UI only).
            Console.Out.WriteLine($"Now listening on: {url}");
        }
    });

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
