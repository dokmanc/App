using System.Net.Security;
using Microsoft.Extensions.Options;
using App.Application;
using App.Infrastructure;
using App.Infrastructure.Logging;
using App.Web.Logging;
using Serilog;
using Serilog.Sinks.SystemConsole.Themes;
using Serilog.Configuration;
using Serilog.Events;
using Serilog.Core;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(args);

    LoggingLevelSwitch minimumLevelSwitch = LoggingLevelControl.CreateSwitch(webApplicationBuilder.Configuration);
    webApplicationBuilder.Services.AddSingleton(minimumLevelSwitch);

    BuildInfo buildInfo = new(
        CommitSha.Resolve(webApplicationBuilder.Environment.ContentRootPath),
        SolutionBuildStamp.Resolve(webApplicationBuilder.Environment.ContentRootPath));

    webApplicationBuilder.Services.AddSingleton(buildInfo);

    webApplicationBuilder.Host.UseSerilog((HostBuilderContext hostBuilderContext, 
                                           IServiceProvider iServiceProvider, 
                                           LoggerConfiguration loggerConfiguration) =>
    {
        LogFileOptions logFileOptions = iServiceProvider.GetRequiredService<IOptions<LogFileOptions>>().Value;
        string logDirectory = logFileOptions.Directory;
        Directory.CreateDirectory(logDirectory);

        LogFileRoller roller = new LogFileRoller(
            logDirectory,
            logFileOptions.MaxFileKb,
            logFileOptions.MaxFolderKb,
            new LiveSerilogLogger<LogFileRoller>());

        void AddRollingFile(LoggerConfiguration configuration)
        {
            configuration.WriteTo.Map(
                keySelector: (LogEvent logEvent) => roller.ResolveKey(logEvent.Timestamp.LocalDateTime),
                configure: (string fileName, LoggerSinkConfiguration writeTo) => writeTo.File(
                    formatter: new ExcludingLogPropertiesJsonFormatter(Array.Empty<string>()),
                    path: Path.Combine(logDirectory, fileName),
                    shared: true),
                sinkMapCountLimit: 1);
        }

        loggerConfiguration
            .ReadFrom.Configuration(hostBuilderContext.Configuration)
            .MinimumLevel.ControlledBy(minimumLevelSwitch)
            .Enrich.FromLogContext()
            .Enrich.With<ExceptionCallerEnricher>()
            .Enrich.WithProperty("Commit", buildInfo.Commit ?? "")
            .WriteTo.Console(theme: AnsiConsoleTheme.Code);

        AddRollingFile(loggerConfiguration);

        bool splunkEnabled = hostBuilderContext.Configuration.GetValue<bool>("Splunk:Enabled");
        string? splunkHecUrl = hostBuilderContext.Configuration["Splunk:HecUrl"];
        string? splunkToken = hostBuilderContext.Configuration["Splunk:Token"];

        if (splunkEnabled
            && !string.IsNullOrWhiteSpace(splunkHecUrl)
            && !string.IsNullOrWhiteSpace(splunkToken))
        {
            SplunkFailureLog.Attach(roller, logDirectory);

            Uri? hecUri = null;

            try
            {
                hecUri = new Uri(splunkHecUrl);
            }
            catch (UriFormatException ex)
            {
                SplunkFailureLog.Report(splunkHecUrl + " " + ex.Message, ex);
            }

            if (hecUri is not null)
            {
                HttpMessageHandler? messageHandler = null;

                if (hecUri.IsLoopback && hecUri.Scheme == Uri.UriSchemeHttps)
                {
                    messageHandler = new HttpClientHandler
                    {
                        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                    };
                }

                loggerConfiguration.WriteTo.Fallible(
                    writeTo => writeTo.EventCollector(
                        splunkHecUrl,
                        splunkToken,
                        renderTemplate: true,
                        renderMessage: true,
                        messageHandler: messageHandler),
                    SplunkFailureLog.SinkListener);
            }
        }
    });

    webApplicationBuilder.Services.Configure<SplunkOptions>(webApplicationBuilder.Configuration.GetSection(SplunkOptions.SectionName));
    webApplicationBuilder.Services.AddHttpClient(SplunkHealthCheck.HttpClientName, client =>
    {
        client.Timeout = TimeSpan.FromSeconds(5);
    })
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = (request, _, _, errors) =>
            errors == SslPolicyErrors.None || request.RequestUri?.IsLoopback == true
    });
    webApplicationBuilder.Services.AddScoped<ISplunkHealthCheck, SplunkHealthCheck>();
    webApplicationBuilder.Services.AddApplication();
    webApplicationBuilder.Services.AddInfrastructure(webApplicationBuilder.Configuration, webApplicationBuilder.Environment.ContentRootPath);
    webApplicationBuilder.Services.AddRazorPages();

    WebApplication? webApplication = webApplicationBuilder.Build();

    Log.Information("Starting web host");

    LogFileOptions? logFileOptions = webApplication.Services.GetRequiredService<IOptions<LogFileOptions>>().Value;

    LogFileRetention.TrimToBudget(
        logFileOptions.Directory,
        (logFileOptions.MaxFolderKb > 0 ? logFileOptions.MaxFolderKb : LogFileOptions.DefaultMaxFolderKb) * 1024,
        webApplication.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(LogFileRetention)));

    webApplication.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.Register(() =>
    {
        Log.Information("Stopping web host");
    });
    
    if (!webApplication.Environment.IsDevelopment())
    {
        webApplication.UseExceptionHandler("/Error");
        webApplication.UseHsts();
    }

    webApplication.UseLogCorrelation();
    webApplication.UseSerilogRequestLogging();
    webApplication.UseHttpsRedirection();
    webApplication.UseRouting();
    webApplication.UseAuthorization();
    webApplication.MapStaticAssets();
    webApplication.MapRazorPages().WithStaticAssets();

    webApplication.Lifetime.ApplicationStarted.Register(() =>
    {
        foreach (string url in webApplication.Urls)
        {
            Log.Information("Web host ready at {Url}", url);
            // Uncolored stdout so Cursor F5 can match serverReadyAction in Launch.json (Serilog ANSI is stripped in the UI only).
            Console.Out.WriteLine($"Now listening on: {url}");
        }
    });

    webApplication.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly.");
    throw;
}
finally
{
    Log.CloseAndFlush();
    SplunkFailureLog.Close();
}
