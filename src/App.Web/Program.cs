using Microsoft.Extensions.Options;
using App.Application;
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
    WebApplicationBuilder? webApplicationBuilder = WebApplication.CreateBuilder(args);

    var minimumLevelSwitch = LoggingLevelControl.CreateSwitch(webApplicationBuilder.Configuration);
    webApplicationBuilder.Services.AddSingleton(minimumLevelSwitch);

    var buildInfo = new BuildInfo(
        CommitSha.Resolve(webApplicationBuilder.Environment.ContentRootPath),
        SolutionBuildStamp.Resolve(webApplicationBuilder.Environment.ContentRootPath));
        
    webApplicationBuilder.Services.AddSingleton(buildInfo);

    webApplicationBuilder.Host.UseSerilog((HostBuilderContext hostBuilderContext, IServiceProvider iServiceProvider, LoggerConfiguration loggerConfiguration) =>
    {
        LogFileOptions logFileOptions = iServiceProvider.GetRequiredService<IOptions<LogFileOptions>>().Value;
        string logDirectory = logFileOptions.Directory;
        Directory.CreateDirectory(logDirectory);
        LogFileRoller roller = new(logDirectory, logFileOptions.MaxFileKb, logFileOptions.MaxFolderKb);

        loggerConfiguration
            .ReadFrom.Configuration(hostBuilderContext.Configuration)
            .MinimumLevel.ControlledBy(minimumLevelSwitch)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Commit", buildInfo.Commit ?? "")
            .WriteTo.Console(theme: AnsiConsoleTheme.Code)
            .WriteTo.Map(
                keySelector: logEvent => roller.ResolveKey(logEvent.Timestamp.LocalDateTime),
                configure: (fileName, writeTo) => writeTo.File(
                    formatter: new CsvTextFormatter(),
                    path: Path.Combine(logDirectory, fileName),
                    shared: true),
                sinkMapCountLimit: 1);
    });

    webApplicationBuilder.Services.AddApplication();
    webApplicationBuilder.Services.AddInfrastructure(webApplicationBuilder.Configuration, webApplicationBuilder.Environment.ContentRootPath);
    webApplicationBuilder.Services.AddRazorPages();

    var app = webApplicationBuilder.Build();

    Log.Information("Starting web host");

    LogFileOptions? logFileOptions = app.Services.GetRequiredService<IOptions<LogFileOptions>>().Value;

    LogFileRetention.TrimToBudget(
        logFileOptions.Directory,
        (logFileOptions.MaxFolderKb > 0 ? logFileOptions.MaxFolderKb : LogFileOptions.DefaultMaxFolderKB) * 1024,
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
