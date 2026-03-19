namespace Infrastructure.Configuration;

/// <summary>
/// Represents the configuration settings for processing CSV files.
/// </summary>
public class CsvSettings
{
    /// <summary>
    /// The configuration section name used to bind settings for CSV data sources.
    /// </summary>
    public const string SectionName = "DataSources:Csv";

    /// <summary>Ruta al directorio que contiene los archivos CSV de encuestas.</summary>
    public string DirectoryPath { get; set; } = string.Empty;

    /// <summary>
    /// Patrón de búsqueda para identificar archivos CSV específicos dentro del directorio configurado.
    /// Este patrón utiliza comodines como '*' o '?' para seleccionar archivos que coincidan.
    /// </summary>
    public string FilePattern { get; set; } = "*.csv";

    /// <summary>Ruta al archivo de almacenamiento intermedio utilizado para procesar encuestas antes de su carga final.</summary>
    public string StagingFilePath { get; set; } = "staging/surveys_staging.json";

    /// <summary>Indica si el CSV tiene encabezado en la primera fila.</summary>
    public bool HasHeader { get; set; } = true;
    
}