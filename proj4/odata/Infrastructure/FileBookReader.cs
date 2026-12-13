using System.Text.Json;
using BooksOData.Domain;

namespace BooksOData.Infrastructure;

public sealed class FileBookReader(string directory) : IBookReader
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<Book>> ReadAllAsync(CancellationToken cancellationToken)
    {
        if (!Directory.Exists(directory))
        {
            return [];
        }

        var books = await Task.WhenAll(
            Directory.EnumerateFiles(directory, "*.json").Select(path => ReadFileAsync(path, cancellationToken)));
        return [.. books.OfType<Book>()];
    }

    public Task<Book?> ReadAsync(Guid id, CancellationToken cancellationToken) =>
        ReadFileAsync(Path.Combine(directory, $"{id}.json"), cancellationToken);

    private static async Task<Book?> ReadFileAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<Book>(stream, SerializerOptions, cancellationToken);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }
}
