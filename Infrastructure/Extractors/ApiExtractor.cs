using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application;
using Application.DTO;
using Application.Interfaces;
using Domain.Models;
using Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Extractors;

/// <summary>
/// Clase responsable de extraer registros de comentarios utilizando una API REST externa.
/// Implementa la interfaz IExtractor para proporcionar una funcionalidad genérica de extracción de datos.
/// </summary>
public class ApiExtractor : IExtractor<CommentRecord>
{
    /// <summary>
    /// Provides an instance of <see cref="IHttpClientFactory"/> used to create
    /// and configure HttpClient instances for querying external REST APIs.
    /// Enables efficient connection pooling, lifecycle management, and standard
    /// practices for handling HTTP communication within the application.
    /// </summary>
    private readonly IHttpClientFactory _httpClientFactory;

    /// <summary>
    /// Represents the configuration settings used by the <see cref="ApiExtractor"/>.
    /// Stores details required to connect to and interact with the external REST API,
    /// including base URL, endpoint paths, API keys, connection timeout duration,
    /// and file paths for local staging.
    /// </summary>
    private readonly ApiSettings _settings;

    /// <summary>
    /// Logger instance used for logging diagnostic messages, warnings, and errors
    /// during the execution of the <see cref="ApiExtractor"/> class.
    /// <para>
    /// This logger is configured to record events such as HTTP requests, responses,
    /// deserialization processes, and exception handling. It enables the tracing of
    /// issues and provides insights into the flow of the application.
    /// </para>
    /// </summary>
    private readonly ILogger<ApiExtractor> _logger;

    /// <summary>
    /// Gets the name of the source from which data is extracted.
    /// This property provides a descriptive name for the data source,
    /// which can be helpful for identifying or logging the origin of extracted data.
    /// </summary>
    public string SourceName => "REST API Comments";

    /// <summary>
    /// Extracts comment records from an external REST API.
    /// </summary>
    /// <remarks>
    /// This class leverages IHttpClientFactory for efficient connection pooling
    /// and secure handling of API key via configuration. The extraction logic supports
    /// fallback to a default public API endpoint if no base URL is defined in the configuration.
    /// </remarks>
    public ApiExtractor(IHttpClientFactory httpClientFactory, IOptions<ApiSettings> settings, ILogger<ApiExtractor> logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<IEnumerable<CommentRecord>> ExtractAsync(
        CancellationToken cancellationToken = default)
    {
        // Si no hay URL base real configurada, usar la API pública de JSONPlaceholder
        var baseUrl = string.IsNullOrWhiteSpace(_settings.BaseUrl) ||
                      _settings.BaseUrl.Contains("YOUR_API")
            ? "https://jsonplaceholder.typicode.com"
            : _settings.BaseUrl;

        var client = _httpClientFactory.CreateClient("EtlApiClient");
        client.BaseAddress = new Uri(baseUrl);
        client.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);

        // Inyectar API Key en cabecera si está configurada (nunca en URL)
        if (!string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
        }

        var endpoint = _settings.CommentsEndpoint.TrimStart('/');

        _logger.LogInformation(
            "[ApiExtractor] Consultando endpoint: {BaseUrl}/{Endpoint}",
            baseUrl, endpoint);

        try
        {
            var response = await client.GetAsync(endpoint, cancellationToken);
            response.EnsureSuccessStatusCode();

            _logger.LogInformation(
                "[ApiExtractor] Respuesta HTTP {StatusCode} recibida.",
                (int)response.StatusCode);

            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                NumberHandling = JsonNumberHandling.AllowReadingFromString
            };

            var apiComments = JsonSerializer.Deserialize<List<ApiCommentDto>>(json, options)
                ?? new List<ApiCommentDto>();

            var records = apiComments.Select(c => new CommentRecord
            {
                Id = c.Id,
                PostId = c.PostId,
                AuthorName = c.Name,
                AuthorEmail = c.Email,
                Body = c.Body,
                SourceApi = $"{baseUrl}/{endpoint}",
                ExtractedAt = DateTime.UtcNow
            }).ToList();

            _logger.LogInformation(
                "[ApiExtractor] {Count} comentarios deserializados correctamente.",
                records.Count);

            return records;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex,
                "[ApiExtractor] Error de red al consultar {BaseUrl}/{Endpoint}",
                baseUrl, endpoint);
            throw;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex,
                "[ApiExtractor] Error al deserializar respuesta JSON.");
            throw;
        }
    }
    
}
