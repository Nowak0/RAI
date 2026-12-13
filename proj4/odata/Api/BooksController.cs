using BooksOData.Domain;
using BooksOData.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;

namespace BooksOData.Api;

public sealed class BooksController(IBookReader reader) : ODataController
{
    [EnableQuery]
    public async Task<ActionResult<IQueryable<Book>>> Get(CancellationToken cancellationToken)
    {
        var books = await reader.ReadAllAsync(cancellationToken);
        return Ok(books.AsQueryable());
    }

    [EnableQuery]
    public async Task<ActionResult<Book>> Get([FromRoute] Guid key, CancellationToken cancellationToken)
    {
        var book = await reader.ReadAsync(key, cancellationToken);
        return book is null ? NotFound() : Ok(book);
    }
}
