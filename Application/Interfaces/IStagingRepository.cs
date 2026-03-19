namespace Application.Interfaces;

public interface IStagingRepository<T>
{
    /// <summary>
    /// Serializes a collection of records and saves them to a staging file asynchronously.
    /// </summary>
    /// <param name="records">The collection of records to serialize and save.</param>
    /// <param name="cancellationToken">An optional token to monitor for cancellation requests during the save operation.</param>
    /// <returns>A task that represents the asynchronous save operation.</returns>
    Task SaveAsync(IEnumerable<T> records, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears the staging repository, removing any existing records or data.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation of clearing the repository.</returns>
    Task ClearAsync(CancellationToken cancellationToken = default);
    
}
