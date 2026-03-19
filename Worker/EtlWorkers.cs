using Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Worker;

/// <summary>
/// Represents a background service that orchestrates ETL (Extract, Transform, Load)
/// operations using a specified interval, as defined in the application configuration.
/// </summary>
/// <remarks>
/// This worker service periodically executes ETL cycles by invoking the methods defined
/// in the provided <see cref="EtlOrchestrator"/>. The interval for executing ETL
/// operations can be configured in the application settings under the key "EtlSettings:IntervalMinutes".
/// </remarks>
/// <example>
/// The ETL Worker logs the start and completion of each ETL cycle and handles exceptions
/// during execution. If the service receives a cancellation request, it gracefully stops
/// the ongoing operations.
/// </example>
/// <threadsafety>
/// This class is thread-safe as it relies on built-in asynchronous patterns
/// and logging mechanisms.
/// </threadsafety>
public class EtlWorker : BackgroundService
{
    /// <summary>
    /// Manages the orchestration of the ETL extraction process, delegating tasks such as
    /// parallel extraction, performance measurement, and persistence to the staging repositories.
    /// Responsible for initiating and coordinating the execution of data extractors specific to
    /// different data sources and formats.
    /// </summary>
    private readonly EtlOrchestrator _orchestrator;

    /// <summary>
    /// Logger instance used to record logs and monitor the execution of the ETL Worker.
    /// Provides functionality to log messages at various levels such as Information, Debug, Warning, and Error.
    /// Commonly utilized for capturing important operational events and troubleshooting during execution.
    /// </summary>
    private readonly ILogger<EtlWorker> _logger;

    /// <summary>
    /// Represents the configuration settings for the ETL Worker Service.
    /// Provides access to key-value pairs from the application's configuration source, such as appsettings.json,
    /// environment variables, or other configuration providers integrated into the application.
    /// Commonly used for retrieving settings such as execution intervals or connection strings.
    /// </summary>
    private readonly IConfiguration _configuration;

    /// <summary>
    /// Represents a background service responsible for managing and orchestrating
    /// an ETL (Extract, Transform, Load) workflow in a scheduled and cyclical manner.
    /// </summary>
    public EtlWorker(EtlOrchestrator orchestrator, ILogger<EtlWorker> logger, IConfiguration configuration)
    {
        _orchestrator = orchestrator;
        _logger = logger;
        _configuration = configuration;
    }

    /// <summary>
    /// Executes the ETL worker process as a background service.
    /// This method continuously performs ETL extraction cycles until the service is stopped.
    /// </summary>
    /// <param name="stoppingToken">A token that signals the cancellation of the background service.</param>
    /// <returns>An asynchronous task that represents the operation of the ETL worker process.</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "ETL Worker Service iniciado en: {Time}", DateTimeOffset.Now);

        // Leer intervalo de ejecución desde configuración (default: 60 minutos)
        var intervalMinutes = _configuration.GetValue<int>("EtlSettings:IntervalMinutes", 60);

        while (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation(
                "━━━ Ciclo ETL iniciado a las {Time} ━━━", DateTimeOffset.Now);

            try
            {
                await _orchestrator.RunExtractionAsync(stoppingToken);

                _logger.LogInformation(
                    "Ciclo ETL completado. Próxima ejecución en {Minutes} minuto(s).",
                    intervalMinutes);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Worker detenido por solicitud de cancelación.");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error no controlado en el ciclo ETL. " +
                    "El servicio reintentará en {Minutes} minuto(s).", intervalMinutes);
            }

            await Task.Delay(TimeSpan.FromMinutes(intervalMinutes), stoppingToken);
        }

        _logger.LogInformation(
            "ETL Worker Service detenido en: {Time}", DateTimeOffset.Now);
    }
}
