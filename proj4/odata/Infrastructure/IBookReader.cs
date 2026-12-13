using BooksOData.Domain;

namespace BooksOData.Infrastructure;

public interface IBookReader
{
    Task<IReadOnlyList<Book>> ReadAllAsync(CancellationToken cancellationToken);
    Task<Book?> ReadAsync(Guid id, CancellationToken cancellationToken);
}
