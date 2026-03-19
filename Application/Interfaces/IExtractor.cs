namespace Application.Interfaces;

public interface IExtractor<T>
{
    /// <summary>
    /// Represents the name or identifier of the data source from which the extraction originates.
    /// Useful for logging, tracking, or debugging data extraction processes.
    /// </summary>
    string SourceName { get; }

    /// <summary>
    /// Asynchronously extracts a collection of data objects.
    /// </summary>
    /// <typeparam name="T">The type of objects to extract.</typeparam>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the collection of extracted objects.</returns>
    Task<IEnumerable<T>> ExtractAsync(CancellationToken cancellationToken = default);
}