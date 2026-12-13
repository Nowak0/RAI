using BooksOData.Domain;
using BooksOData.Infrastructure;
using Microsoft.AspNetCore.OData;
using Microsoft.OData.Edm;
using Microsoft.OData.ModelBuilder;

var builder = WebApplication.CreateBuilder(args);

var booksDirectory = Path.GetFullPath(
    builder.Configuration["BooksDirectory"] ?? "../server/data/books",
    builder.Environment.ContentRootPath);

builder.Services.AddSingleton<IBookReader>(new FileBookReader(booksDirectory));
builder.Services
    .AddControllers()
    .AddOData(options => options
        .Select()
        .Filter()
        .OrderBy()
        .Count()
        .SetMaxTop(100)
        .AddRouteComponents("odata", BuildEdmModel()));

var app = builder.Build();
app.MapControllers();
await app.RunAsync();

static IEdmModel BuildEdmModel()
{
    var modelBuilder = new ODataConventionModelBuilder();
    modelBuilder.EntitySet<Book>("Books");
    return modelBuilder.GetEdmModel();
}
