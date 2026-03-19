namespace Infrastructure.Configuration;

public class ApiSettings
{
    public const string SectionName = "DataSources:Api";

    /// <summary>
    /// Represents the base URL of the API endpoint to be used for consuming resources.
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Represents the relative path of the endpoint used to retrieve comments from the API.
    /// </summary>
    public string CommentsEndpoint { get; set; } = "/comments";

    /// <summary>Authentication token required for accessing the API.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Specifies the timeout duration, in seconds, for HTTP requests made to the API.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>Ruta del archivo de staging donde se vuelcan los datos extraídos.</summary>
    public string StagingFilePath { get; set; } = "staging/comments_staging.json";
}
