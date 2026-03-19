using System.Text.Json;
using Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Repositories;

/// <summary>
/// A repository implementation for staging data in a JSON file.
/// </summary>
/// <typeparam name="T">The type of the records managed by the repository.</typeparam>
public class JsonFileStagingRepository<T> : IStagingRepository<T>
{
    /// <summary>
    /// Specifies the fully qualified file system path where the staging data is stored.
    /// This path is used to read from or write data to a JSON file that serves as
    /// a temporary storage medium during the application's operations.
    /// </summary>
    private readonly string _filePath;

    /// <summary>
    /// Logger instance used for recording informational, debugging, and error messages
    /// within the <c>JsonFileStagingRepository</c> class.
    /// </summary>
    /// <remarks>
    /// This instance of <see cref="ILogger{TCategoryName}"/> is utilized to document relevant events,
    /// such as creation of directories, successful save operations, and file deletion during
    /// the staging process. It assists in tracking the execution flow and troubleshooting issues.
    /// </remarks>
    private readonly ILogger<JsonFileStagingRepository<T>> _logger;

    /// <summary>
    /// Represents the options used by the JSON serializer in the <see cref="JsonFileStagingRepository{T}"/> class.
    /// These options are configured to control the JSON serialization behavior, such as formatting the output with indentation.
    /// </summary>
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    /// <summary>
    /// A repository implementation for handling staging data by serializing objects to JSON
    /// and storing them in a file on the file system.
    /// Provides methods for saving and clearing the staged data.
    /// </summary>
    /// <typeparam name="T">The type of the entities being staged.</typeparam>
    public JsonFileStagingRepository(string filePath, ILogger<JsonFileStagingRepository<T>> logger)
    {
        _filePath = filePath;
        _logger = logger;
    }

    /// <summary>
    /// Serializes the provided records into JSON format and writes them to the staging file.
    /// Creates the required directory structure if it does not exist.
    /// </summary>
    /// <param name="records">The collection of records to be serialized and saved to the staging file.</param>
    /// <param name="cancellationToken">A cancellation token to monitor for task cancellation requests.</param>
    /// <returns>A task representing the asynchronous save operation.</returns>
    public async Task SaveAsync(IEnumerable<T> records, CancellationToken cancellationToken = default)
    {
        var list = records.ToList();

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
            _logger.LogInformation("[Staging] Directorio creado: {Directory}", directory);
        }

        var json = JsonSerializer.Serialize(list, _jsonOptions);
        await File.WriteAllTextAsync(_filePath, json, cancellationToken);

        _logger.LogInformation(
            "[Staging] {Count} registros guardados en: {FilePath}",
            list.Count, _filePath);
    }

    /// <summary>
    /// Removes the staging file if it exists, preparing for a new extraction.
    /// Logs the operation's outcome.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous clear operation.</returns>
    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        if (File.Exists(_filePath))
        {
            File.Delete(_filePath);
            _logger.LogInformation("[Staging] Archivo de staging eliminado: {FilePath}", _filePath);
        }
        else
        {
            _logger.LogDebug("[Staging] No había archivo previo en: {FilePath}", _filePath);
        }

        return Task.CompletedTask;
    }
}