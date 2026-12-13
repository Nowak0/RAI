using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TransitDesk.Tests;

public class MiddlewareAndStatusPagesTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public MiddlewareAndStatusPagesTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task UnknownUrl_ReturnsNotFoundPageFromErrorsController()
    {
        var response = await _client.GetAsync("/doesnt/exist/page");
        
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("404");
    }

    [Fact]
    public async Task RestrictedAction_ReturnsForbiddenPageWithOriginalStatus()
    {
        var response = await _client.GetAsync("/Home/Restricted");
        
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("403");
    }
}