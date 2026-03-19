using Application.Interfaces;
using Application.Services;
using Domain.Models;
using EtlWorkerService.Infrastructure.Extractors;
using Infrastructure.Configuration;
using Infrastructure.Extractors;
using Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Worker;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File(
        path: "logs/etl-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Iniciando ETL Worker Service...");

    var builder = Host.CreateApplicationBuilder(args);

    // Integrar Serilog con el sistema de logging de .NET
    builder.Logging.ClearProviders();
    builder.Services.AddSerilog(Log.Logger);

    // ──────────────────────────────────────────────────────────────────────
    // CONFIGURACIÓN — Mapeo de secciones de appsettings.json
    // ──────────────────────────────────────────────────────────────────────
    builder.Services.Configure<CsvSettings>(
        builder.Configuration.GetSection(CsvSettings.SectionName));

    builder.Services.Configure<DatabaseSettings>(
        builder.Configuration.GetSection(DatabaseSettings.SectionName));

    builder.Services.Configure<ApiSettings>(
        builder.Configuration.GetSection(ApiSettings.SectionName));

    // ──────────────────────────────────────────────────────────────────────
    // HTTP CLIENT — IHttpClientFactory con políticas de resiliencia
    // ──────────────────────────────────────────────────────────────────────
    builder.Services.AddHttpClient("EtlApiClient", client =>
    {
        client.DefaultRequestHeaders.Add("Accept", "application/json");
        client.DefaultRequestHeaders.Add("User-Agent", "EtlWorkerService/1.0");
    });

    // ──────────────────────────────────────────────────────────────────────
    // EXTRACTORES — Registrados por su interfaz (Dependency Inversion)
    // ──────────────────────────────────────────────────────────────────────
    builder.Services.AddScoped<IExtractor<SurveyRecord>, CsvExtractor>();
    builder.Services.AddScoped<IExtractor<ReviewRecord>, DatabaseExtractor>();
    builder.Services.AddScoped<IExtractor<CommentRecord>, ApiExtractor>();

    // ──────────────────────────────────────────────────────────────────────
    // STAGING REPOSITORIES — Rutas configurables por fuente
    // ──────────────────────────────────────────────────────────────────────
    builder.Services.AddScoped<IStagingRepository<SurveyRecord>>(sp =>
    {
        var config = sp.GetRequiredService<IConfiguration>();
        var path = config["DataSources:Csv:StagingFilePath"] ?? "staging/surveys_staging.json";
        var logger = sp.GetRequiredService<ILogger<JsonFileStagingRepository<SurveyRecord>>>();
        return new JsonFileStagingRepository<SurveyRecord>(path, logger);
    });

    builder.Services.AddScoped<IStagingRepository<ReviewRecord>>(sp =>
    {
        var config = sp.GetRequiredService<IConfiguration>();
        var path = config["DataSources:Database:StagingFilePath"] ?? "staging/reviews_staging.json";
        var logger = sp.GetRequiredService<ILogger<JsonFileStagingRepository<ReviewRecord>>>();
        return new JsonFileStagingRepository<ReviewRecord>(path, logger);
    });

    builder.Services.AddScoped<IStagingRepository<CommentRecord>>(sp =>
    {
        var config = sp.GetRequiredService<IConfiguration>();
        var path = config["DataSources:Api:StagingFilePath"] ?? "staging/comments_staging.json";
        var logger = sp.GetRequiredService<ILogger<JsonFileStagingRepository<CommentRecord>>>();
        return new JsonFileStagingRepository<CommentRecord>(path, logger);
    });

    // ──────────────────────────────────────────────────────────────────────
    // ORQUESTADOR Y WORKER
    // ──────────────────────────────────────────────────────────────────────
    builder.Services.AddScoped<EtlOrchestrator>();
    builder.Services.AddHostedService<EtlWorker>();

    var host = builder.Build();
    await host.RunAsync();

    return 0;
}
catch (Exception ex)
{
    Log.Fatal(ex, "El ETL Worker Service terminó inesperadamente.");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}