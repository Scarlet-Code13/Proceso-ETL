namespace Infrastructure.Configuration;

/// <summary>
/// Represents the configuration settings for interacting with a database.
/// </summary>
/// <remarks>
/// This class is used to map and store configuration values for database-related operations,
/// which are typically read from a configuration file such as appsettings.json.
/// The settings include connection details, table name, batch size for operations,
/// and the file path for storing intermediate data in staging scenarios.
/// </remarks>
public class DatabaseSettings
{
    /// <summary>
    /// Constante que define el nombre de la sección en el archivo de configuración (appsettings.json)
    /// donde se encuentran los parámetros relacionados con la base de datos.
    /// </summary>
    public const string SectionName = "DataSources:Database";

    /// <summary>
    /// Connection string used to connect to the database. It is typically retrieved
    /// from configuration settings, such as appsettings.json or environment variables,
    /// to manage sensitive information securely.
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// Nombre de la tabla en la base de datos que será consultada.
    /// Este valor se utiliza para construir dinámicamente las consultas SQL
    /// y especificar la fuente de extracción de datos.
    /// </summary>
    public string TableName { get; set; } = "Reviews";

    /// <summary>Número máximo de registros por consulta (paginación).</summary>
    public int BatchSize { get; set; } = 1000;

    /// <summary>
    /// Ruta del archivo de staging. Este archivo se utiliza para almacenar datos temporalmente
    /// antes de ser procesados o transferidos a su ubicación definitiva.
    /// </summary>
    public string StagingFilePath { get; set; } = "staging/reviews_staging.json";
}
