using System.Diagnostics;
using Application.Interfaces;
using Domain.Models;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// Orquestador del proceso de Extracción (E del ETL).
/// Coordina todos los extractores de manera paralela, mide rendimiento
/// y delega la persistencia al repositorio de staging.
/// </summary>
public class EtlOrchestrator
{
    private readonly IExtractor<SurveyRecord> _csvExtractor;
    private readonly IExtractor<ReviewRecord> _dbExtractor;
    private readonly IExtractor<CommentRecord> _apiExtractor;
    private readonly IStagingRepository<SurveyRecord> _surveyStagingRepo;
    private readonly IStagingRepository<ReviewRecord> _reviewStagingRepo;
    private readonly IStagingRepository<CommentRecord> _commentStagingRepo;
    private readonly ILogger<EtlOrchestrator> _logger;

    public EtlOrchestrator(
        IExtractor<SurveyRecord> csvExtractor,
        IExtractor<ReviewRecord> dbExtractor,
        IExtractor<CommentRecord> apiExtractor,
        IStagingRepository<SurveyRecord> surveyStagingRepo,
        IStagingRepository<ReviewRecord> reviewStagingRepo,
        IStagingRepository<CommentRecord> commentStagingRepo,
        ILogger<EtlOrchestrator> logger)
    {
        _csvExtractor = csvExtractor;
        _dbExtractor = dbExtractor;
        _apiExtractor = apiExtractor;
        _surveyStagingRepo = surveyStagingRepo;
        _reviewStagingRepo = reviewStagingRepo;
        _commentStagingRepo = commentStagingRepo;
        _logger = logger;
    }

    /// <summary>
    /// Ejecuta el proceso de extracción completo.
    /// Las tres fuentes se procesan en paralelo para maximizar el rendimiento.
    /// </summary>
    public async Task RunExtractionAsync(CancellationToken cancellationToken)
    {
        var totalStopwatch = Stopwatch.StartNew();

        _logger.LogInformation("=== INICIO DEL PROCESO ETL - EXTRACCIÓN ===");
        _logger.LogInformation("Timestamp UTC: {Timestamp}", DateTime.UtcNow);

        try
        {
            // Limpiar staging previo antes de una nueva extracción
            _logger.LogInformation("Limpiando datos de staging anteriores...");
            await Task.WhenAll(
                _surveyStagingRepo.ClearAsync(cancellationToken),
                _reviewStagingRepo.ClearAsync(cancellationToken),
                _commentStagingRepo.ClearAsync(cancellationToken)
            );

            // Ejecutar las tres extracciones en paralelo (rendimiento + escalabilidad)
            _logger.LogInformation("Iniciando extracción paralela desde {Count} fuentes...", 3);

            var extractionTasks = new[]
            {
                ExtractAndStageAsync(
                    _csvExtractor, _surveyStagingRepo,
                    "CSV (Encuestas)", cancellationToken),

                ExtractAndStageAsync(
                    _dbExtractor, _reviewStagingRepo,
                    "Base de Datos (Reseñas)", cancellationToken),

                ExtractAndStageAsync(
                    _apiExtractor, _commentStagingRepo,
                    "API REST (Comentarios)", cancellationToken)
            };

            var results = await Task.WhenAll(extractionTasks);

            totalStopwatch.Stop();

            _logger.LogInformation("=== EXTRACCIÓN COMPLETADA ===");
            _logger.LogInformation("Total registros extraídos: {Total}",
                results.Sum(r => r));
            _logger.LogInformation("Tiempo total de extracción: {ElapsedMs} ms",
                totalStopwatch.ElapsedMilliseconds);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("El proceso de extracción fue cancelado.");
            throw;
        }
        catch (Exception ex)
        {
            totalStopwatch.Stop();
            _logger.LogError(ex,
                "Error crítico en el proceso ETL tras {ElapsedMs} ms",
                totalStopwatch.ElapsedMilliseconds);
            throw;
        }
    }

    /// <summary>
    /// Wrapper que ejecuta la extracción y persiste los resultados al staging,
    /// midiendo el tiempo individual por fuente.
    /// </summary>
    private async Task<int> ExtractAndStageAsync<T>(
        IExtractor<T> extractor,
        IStagingRepository<T> stagingRepo,
        string sourceName,
        CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        _logger.LogInformation("[{Source}] Iniciando extracción...", sourceName);

        try
        {
            var records = (await extractor.ExtractAsync(cancellationToken)).ToList();
            sw.Stop();

            _logger.LogInformation(
                "[{Source}] Extracción exitosa: {Count} registros en {ElapsedMs} ms",
                sourceName, records.Count, sw.ElapsedMilliseconds);

            await stagingRepo.SaveAsync(records, cancellationToken);

            _logger.LogInformation(
                "[{Source}] Datos guardados en staging correctamente.", sourceName);

            return records.Count;
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex,
                "[{Source}] Error durante la extracción tras {ElapsedMs} ms.",
                sourceName, sw.ElapsedMilliseconds);
            // Devolvemos 0 para no detener las demás extracciones (resiliencia parcial)
            return 0;
        }
    }
}