using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProjectDefense.Core.DTOs;
using ProjectDefense.Web.Data;

namespace ProjectDefense.Tests;

public class ProjectDefenseWebFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"ApiTests_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(_databaseName));
        });
    }
}

public class MinimalApiIntegrationTests : IClassFixture<ProjectDefenseWebFactory>
{
    private readonly ProjectDefenseWebFactory _factory;

    public MinimalApiIntegrationTests(ProjectDefenseWebFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetRooms_ReturnsOkWithRoomDtos()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/rooms");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        var rooms = await response.Content.ReadFromJsonAsync<List<RoomDto>>();
        rooms.Should().NotBeNullOrEmpty();
        rooms!.Should().Contain(r => r.RoomNumber == "EA214" && r.Name == "Network Laboratory" && r.Capacity == 16);
    }

    [Fact]
    public async Task GetAvailableSlots_ReturnsOkWithSlotDtos()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/slots/available");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.Should().Contain("\"slotId\"").And.Contain("\"roomName\"").And.Contain("\"lecturerName\"")
            .And.Contain("\"startTime\"").And.Contain("\"endTime\"");
        json.Should().NotContain("passwordHash").And.NotContain("lecturerAvailability");

        var slots = await response.Content.ReadFromJsonAsync<List<AvailableSlotDto>>();
        slots.Should().NotBeNullOrEmpty();
        slots!.Should().OnlyContain(s => s.StartTime > DateTime.Now && s.EndTime > s.StartTime);
    }

    [Fact]
    public async Task BookSlot_SecondBookingForSameStudent_ReturnsConflict()
    {
        var client = _factory.CreateClient();
        var slots = await client.GetFromJsonAsync<List<AvailableSlotDto>>("/api/slots/available");
        var first = slots![0];
        var second = slots[1];

        var ok = await client.PostAsJsonAsync($"/api/slots/{first.SlotId}/book", new BookSlotRequestDto(first.SlotId, DbSeeder.Student2Email));
        var conflict = await client.PostAsJsonAsync($"/api/slots/{second.SlotId}/book", new BookSlotRequestDto(second.SlotId, DbSeeder.Student2Email));

        ok.StatusCode.Should().Be(HttpStatusCode.OK);
        conflict.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await conflict.Content.ReadAsStringAsync()).Should().Contain("error");
    }

    [Fact]
    public async Task BookSlot_MismatchedId_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/slots/1/book", new BookSlotRequestDto(2, DbSeeder.Student1Email));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task LecturerPage_AnonymousUser_IsRedirectedToLogin()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/Lecturer/Rooms");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Contain("/Identity/Account/Login");
    }

    [Theory]
    [InlineData("/Identity/Account/Login")]
    [InlineData("/Identity/Account/Register")]
    public async Task AccountPages_AnonymousUser_AreAccessible(string url)
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
