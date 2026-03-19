

using Microsoft.Extensions.Options;
using System.Globalization;
using Application.Interfaces;
using CsvHelper;
using CsvHelper.Configuration;
using Domain.Models;
using Infrastructure.Configuration;
using Microsoft.Extensions.Logging;

namespace EtlWorkerService.Infrastructure.Extractors;

/// <summary>
/// Extractor de datos desde archivos CSV (encuestas internas).
/// Utiliza CsvHelper para parsing eficiente y tipado con soporte
/// para múltiples archivos en un mismo directorio.
/// </summary>
public class CsvExtractor : IExtractor<SurveyRecord>
{
    /// <summary>
    /// Configuration settings used by the CsvExtractor class for processing CSV files.
    /// These settings include the directory path containing CSV files,
    /// the file name pattern used for matching files, staging file path,
    /// and options related to CSV file structure such as header presence.
    /// </summary>
    private readonly CsvSettings _settings;

    /// <summary>
    /// Logger instance for the <see cref="CsvExtractor"/> class.
    /// Used to log informational messages, warnings, errors, and debugging details
    /// during the CSV extraction process.
    /// </summary>
    private readonly ILogger<CsvExtractor> _logger;

    /// <summary>
    /// Gets the name of the data source being extracted by the extractor.
    /// </summary>
    /// <remarks>
    /// This property is used to identify the origin of the data being processed
    /// by the extractor, which is particularly useful for logging, debugging, or
    /// in cases where data is coming from multiple sources. In the context of
    /// the <see cref="CsvExtractor"/> class, the source name is predefined
    /// as "CSV Surveys".
    /// </remarks>
    public string SourceName => "CSV Surveys";

    public CsvExtractor(IOptions<CsvSettings> settings, ILogger<CsvExtractor> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Extracts survey records asynchronously from CSV files located
    /// in a specified directory. Utilizes preconfigured CSV settings
    /// for file pattern and directory path. Handles multiple files
    /// and supports cancellation.
    /// </summary>
    /// <param name="cancellationToken">
    /// Token to monitor for cancellation requests during the extraction process.
    /// </param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains
    /// a collection of survey records extracted from the CSV files.
    /// </returns>
    public async Task<IEnumerable<SurveyRecord>> ExtractAsync(
        CancellationToken cancellationToken = default)
    {
        var allRecords = new List<SurveyRecord>();

        if (!Directory.Exists(_settings.DirectoryPath))
        {
            _logger.LogWarning(
                "[CsvExtractor] Directorio no encontrado: {Path}. " +
                "Usando datos de ejemplo para demostración.",
                _settings.DirectoryPath);

            // En ausencia de archivos reales, retornamos datos de muestra
            return GetSampleData();
        }

        var csvFiles = Directory.GetFiles(
            _settings.DirectoryPath, _settings.FilePattern);

        _logger.LogInformation(
            "[CsvExtractor] {Count} archivo(s) CSV encontrado(s) en {Path}",
            csvFiles.Length, _settings.DirectoryPath);

        foreach (var filePath in csvFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var records = await ReadCsvFileAsync(filePath, cancellationToken);
                allRecords.AddRange(records);
                _logger.LogDebug(
                    "[CsvExtractor] Archivo procesado: {File} → {Count} registros",
                    Path.GetFileName(filePath), records.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "[CsvExtractor] Error al procesar archivo: {File}", filePath);
            }
        }

        return allRecords;
    }

    private async Task<List<SurveyRecord>> ReadCsvFileAsync(
        string filePath, CancellationToken cancellationToken)
    {
        var records = new List<SurveyRecord>();

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = _settings.HasHeader,
            MissingFieldFound = null,           // Ignorar campos faltantes
            BadDataFound = null,                // Ignorar filas con datos malformados
            TrimOptions = TrimOptions.Trim,
        };

        // StreamReader con buffer asíncrono para archivos grandes
        await using var stream = new FileStream(
            filePath, FileMode.Open, FileAccess.Read,
            FileShare.Read, bufferSize: 4096, useAsync: true);

        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, config);

        // Lectura asíncrona registro por registro
        await foreach (var row in csv.GetRecordsAsync<SurveyRecordCsvMap>(cancellationToken))
        {
            records.Add(new SurveyRecord
            {
                RespondentName = row.RespondentName,
                Department = row.Department,
                SatisfactionScore = row.SatisfactionScore,
                Comments = row.Comments,
                SurveyDate = row.SurveyDate,
                SourceFile = Path.GetFileName(filePath),
                ExtractedAt = DateTime.UtcNow
            });
        }

        return records;
    }

    /// <summary>
    /// Provides sample data for demonstration purposes in the absence of physical files.
    /// </summary>
    /// <returns>
    /// A collection of pre-defined survey data records, including responder information,
    /// satisfaction scores, comments, and metadata such as source file and extraction timestamp.
    /// </returns>
    private static IEnumerable<SurveyRecord> GetSampleData() =>
    [
        new()
        {
            Id = 1, RespondentName = "Ana García", Department = "TI",
                SatisfactionScore = 4, Comments = "Buen ambiente de trabajo",
                SurveyDate = DateTime.Today.AddDays(-30),
                SourceFile = "sample.csv", ExtractedAt = DateTime.UtcNow },
        new() { Id = 2, RespondentName = "Luis Pérez", Department = "RRHH",
                SatisfactionScore = 5, Comments = "Excelente gestión",
                SurveyDate = DateTime.Today.AddDays(-28),
                SourceFile = "sample.csv", ExtractedAt = DateTime.UtcNow },
        new() { Id = 3, RespondentName = "María López", Department = "Finanzas",
                SatisfactionScore = 3, Comments = "Mejorar comunicación",
                SurveyDate = DateTime.Today.AddDays(-25),
                SourceFile = "sample.csv", ExtractedAt = DateTime.UtcNow },
    ];

    /// <summary>
    /// Defines mapping between CSV columns and properties of the SurveyRecord data transfer object.
    /// Used by the CsvHelper library to parse and transform CSV rows into strongly-typed objects.
    /// </summary>
    private class SurveyRecordCsvMap
    {
        public string? RespondentName { get; set; }

        /// <summary>
        /// Represents the name or identification of a department.
        /// </summary>
        public string? Department { get; set; }
        public int SatisfactionScore { get; set; }

        /// <summary>
        /// Gets or sets the comments provided by the survey respondent.
        /// Represents any additional feedback or remarks included in the survey responses.
        /// </summary>
        public string? Comments { get; set; }
        public DateTime SurveyDate { get; set; }
    }
}
