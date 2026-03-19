

using System.Data;
using Application.Interfaces;
using Domain.Models;
using Infrastructure.Configuration;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Extractors;

/// <summary>
/// Extracts data from a relational SQL Server database.
/// Relies on raw ADO.NET for precise control over query execution and
/// implements pagination using OFFSET/FETCH to handle large datasets.
/// </summary>
public class DatabaseExtractor : IExtractor<ReviewRecord>
{
    /// <summary>
    /// Represents the configuration settings for connecting to and extracting data
    /// from a relational database. This instance of <c>DatabaseSettings</c> is used by
    /// the <c>DatabaseExtractor</c> to configure connection strings, batch sizes,
    /// table names, and staging file paths for the data extraction process.
    /// </summary>
    private readonly DatabaseSettings _settings;
    private readonly ILogger<DatabaseExtractor> _logger;

    /// <summary>
    /// Gets the name of the data source utilized by the extractor.
    /// This property provides a descriptive identifier for the source
    /// from which data is being extracted, such as a database or an API.
    /// </summary>
    public string SourceName => "SQL Server Reviews";

    public DatabaseExtractor(
        IOptions<DatabaseSettings> settings,
        ILogger<DatabaseExtractor> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Asynchronously extracts review records from a SQL Server database.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the collection of extracted review records.</returns>
    public async Task<IEnumerable<ReviewRecord>> ExtractAsync(
        CancellationToken cancellationToken = default)
    {
        // Si no hay connection string configurado, usar datos de muestra
        if (string.IsNullOrWhiteSpace(_settings.ConnectionString) ||
            _settings.ConnectionString.Contains("YOUR_SERVER"))
        {
            _logger.LogWarning(
                "[DatabaseExtractor] Sin conexión real configurada. " +
                "Retornando datos de ejemplo para demostración.");
            return GetSampleData();
        }

        var allRecords = new List<ReviewRecord>();
        int offset = 0;

        try
        {
            await using var connection = new SqlConnection(_settings.ConnectionString);
            await connection.OpenAsync(cancellationToken);

            _logger.LogInformation(
                "[DatabaseExtractor] Conexión establecida. Iniciando lectura paginada " +
                "con BatchSize={BatchSize}...", _settings.BatchSize);

            // Paginación para evitar cargar todo el dataset en memoria (escalabilidad)
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var batch = await FetchBatchAsync(
                    connection, offset, _settings.BatchSize, cancellationToken);

                if (!batch.Any()) break;

                allRecords.AddRange(batch);
                offset += batch.Count;

                _logger.LogDebug(
                    "[DatabaseExtractor] Lote procesado: {Offset} registros acumulados.",
                    offset);
            }
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex,
                "[DatabaseExtractor] Error SQL al consultar tabla {Table}",
                _settings.TableName);
            throw;
        }

        _logger.LogInformation(
            "[DatabaseExtractor] Total de reseñas extraídas: {Count}", allRecords.Count);

        return allRecords;
    }

    private async Task<List<ReviewRecord>> FetchBatchAsync(
        SqlConnection connection,
        int offset,
        int batchSize,
        CancellationToken cancellationToken)
    {
        var records = new List<ReviewRecord>();

        // Consulta parametrizada — previene SQL Injection (seguridad)
        const string query = @"
            SELECT Id, ProductId, ReviewerName, Rating, ReviewText, ReviewDate
            FROM [{TableName}] WITH (NOLOCK)
            ORDER BY Id
            OFFSET @Offset ROWS FETCH NEXT @BatchSize ROWS ONLY;";

        var sql = query.Replace("{TableName}", _settings.TableName);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Offset", SqlDbType.Int).Value = offset;
        command.Parameters.Add("@BatchSize", SqlDbType.Int).Value = batchSize;
        command.CommandTimeout = 120;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            records.Add(new ReviewRecord
            {
                Id = reader.GetInt32("Id"),
                ProductId = reader.IsDBNull("ProductId") ? null : reader.GetString("ProductId"),
                ReviewerName = reader.IsDBNull("ReviewerName") ? null : reader.GetString("ReviewerName"),
                Rating = reader.GetInt32("Rating"),
                ReviewText = reader.IsDBNull("ReviewText") ? null : reader.GetString("ReviewText"),
                ReviewDate = reader.GetDateTime("ReviewDate"),
                SourceDatabase = _settings.TableName,
                ExtractedAt = DateTime.UtcNow
            });
        }

        return records;
    }

    /// <summary>
    /// Retrieves a collection of sample data records populated with
    /// predefined values. This method is used as a fallback option
    /// when no actual database connection is configured, typically
    /// for demonstration or testing purposes.
    /// </summary>
    /// <returns>
    /// An enumerable collection of <see cref="ReviewRecord"/> objects,
    /// each containing synthesized sample data.
    /// </returns>
    private static IEnumerable<ReviewRecord> GetSampleData() =>
    [
        new() { Id = 1, ProductId = "PROD-001", ReviewerName = "Carlos M.",
                Rating = 5, ReviewText = "Excelente producto, muy recomendado.",
                ReviewDate = DateTime.Today.AddDays(-10),
                SourceDatabase = "Reviews_Sample", ExtractedAt = DateTime.UtcNow },
        new() { Id = 2, ProductId = "PROD-002", ReviewerName = "Diana R.",
                Rating = 3, ReviewText = "Cumple con lo básico pero puede mejorar.",
                ReviewDate = DateTime.Today.AddDays(-7),
                SourceDatabase = "Reviews_Sample", ExtractedAt = DateTime.UtcNow },
        new() { Id = 3, ProductId = "PROD-001", ReviewerName = "Ernesto S.",
                Rating = 4, ReviewText = "Buen balance calidad-precio.",
                ReviewDate = DateTime.Today.AddDays(-5),
                SourceDatabase = "Reviews_Sample", ExtractedAt = DateTime.UtcNow },
    ];
}
