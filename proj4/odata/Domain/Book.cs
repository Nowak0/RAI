namespace BooksOData.Domain;

public sealed class Book
{
    public required Guid Id { get; init; }
    public required string Author { get; init; }
    public required string Title { get; init; }
    public required decimal Price { get; init; }
    public required string Publisher { get; init; }
    public required IList<string> Keywords { get; init; }
    public string? BorrowedBy { get; init; }
}
