using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TransitRadar.Tests;

public class AuthAndWatchpointsApiTests : IClassFixture<TransitRadarApiFactory>
{
    private readonly TransitRadarApiFactory _factory;

    public AuthAndWatchpointsApiTests(TransitRadarApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetWatchpoints_WithoutToken_Returns401_AndAfterRegisterAndLogin_Returns200()
    {
        var client = _factory.CreateClient();

        var anonymous = await client.GetAsync("/api/watchpoints");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var token = await RegisterAndLoginAsync(client, "goluch");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var authorized = await client.GetAsync("/api/watchpoints");
        Assert.Equal(HttpStatusCode.OK, authorized.StatusCode);
        Assert.Equal("[]", await authorized.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_IssuesHs256TokenWithStandardClaims()
    {
        var client = _factory.CreateClient();
        var token = await RegisterAndLoginAsync(client, "claims_user");

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("HS256", jwt.Header.Alg);
        Assert.True(Guid.TryParse(jwt.Subject, out _));
        Assert.Equal("claims_user", jwt.Payload[JwtRegisteredClaimNames.UniqueName]?.ToString());
        Assert.True(jwt.ValidTo > DateTime.UtcNow);
    }

    [Fact]
    public async Task GetWatchpoints_WithForgedToken_Returns401()
    {
        var client = _factory.CreateClient();
        var token = await RegisterAndLoginAsync(client, "forger");
        var parts = token.Split('.');
        var forged = $"{parts[0]}.{parts[1]}.{new string('A', parts[2].Length)}";
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", forged);

        var response = await client.GetAsync("/api/watchpoints");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_ExistingLogin_Returns409_AndShortPassword_Returns400()
    {
        var client = _factory.CreateClient();
        await RegisterAndLoginAsync(client, "duplicate_user");

        var duplicate = await client.PostAsJsonAsync("/api/auth/register", new { login = "Duplicate_User", password = "Password123!" });
        var shortPassword = await client.PostAsJsonAsync("/api/auth/register", new { login = "short_pw", password = "123" });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, shortPassword.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var client = _factory.CreateClient();
        await RegisterAndLoginAsync(client, "wrong_pw");

        var response = await client.PostAsJsonAsync("/api/auth/login", new { login = "wrong_pw", password = "invalid!" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Watchpoints_FullCrud_WithLiveDelayAggregation()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await RegisterAndLoginAsync(client, "crud_user"));

        var create = await client.PostAsJsonAsync("/api/watchpoints", new
        {
            stopId = 2019,
            customLabel = "Powrót z Wydziału ETI",
            delayThresholdSeconds = 180,
            filteredLines = new[] { "6", "12" }
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetString();
        Assert.False(created.TryGetProperty("passwordHash", out _));

        var boards = await client.GetFromJsonAsync<JsonElement>("/api/watchpoints");
        var board = boards[0];
        Assert.Equal("Miszewskiego", board.GetProperty("stopName").GetString());
        Assert.Equal(2, board.GetProperty("departures").GetArrayLength());
        Assert.Equal(1, board.GetProperty("alertCount").GetInt32());

        var update = await client.PutAsJsonAsync($"/api/watchpoints/{id}", new
        {
            customLabel = "Dom",
            delayThresholdSeconds = 600,
            filteredLines = Array.Empty<string>()
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var updatedBoard = (await client.GetFromJsonAsync<JsonElement>("/api/watchpoints"))[0];
        Assert.Equal("Dom", updatedBoard.GetProperty("customLabel").GetString());
        Assert.Equal(3, updatedBoard.GetProperty("departures").GetArrayLength());
        Assert.Equal(0, updatedBoard.GetProperty("alertCount").GetInt32());

        var invalidUpdate = await client.PutAsJsonAsync($"/api/watchpoints/{id}", new { customLabel = "Dom", delayThresholdSeconds = 4000 });
        Assert.Equal(HttpStatusCode.BadRequest, invalidUpdate.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/watchpoints/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/watchpoints/{id}")).StatusCode);
    }

    [Fact]
    public async Task Watchpoints_OfAnotherUser_AreNotAccessible()
    {
        var owner = _factory.CreateClient();
        owner.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await RegisterAndLoginAsync(owner, "owner_user"));
        var create = await owner.PostAsJsonAsync("/api/watchpoints", new { stopId = 1475, customLabel = "Oliwa", delayThresholdSeconds = 60 });
        var id = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        var intruder = _factory.CreateClient();
        intruder.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await RegisterAndLoginAsync(intruder, "intruder_user"));

        Assert.Equal("[]", await (await intruder.GetAsync("/api/watchpoints")).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await intruder.DeleteAsync($"/api/watchpoints/{id}")).StatusCode);
    }

    [Fact]
    public async Task Viewport_ReturnsOnlyObjectsInsideBoundingBox()
    {
        var client = _factory.CreateClient();

        var viewport = await client.GetFromJsonAsync<JsonElement>(
            "/api/ztm/viewport?minLat=54.36&maxLat=54.38&minLon=18.60&maxLon=18.63");

        Assert.Equal(1, viewport.GetProperty("stops").GetArrayLength());
        Assert.Equal(2019, viewport.GetProperty("stops")[0].GetProperty("stopId").GetInt32());
        Assert.Equal(1, viewport.GetProperty("vehicles").GetArrayLength());
    }

    [Fact]
    public async Task Swagger_ExposesBearerAuthSecurityScheme()
    {
        var client = _factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("BearerAuth");

        Assert.Equal("http", scheme.GetProperty("type").GetString());
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
    }

    private static async Task<string> RegisterAndLoginAsync(HttpClient client, string login)
    {
        var credentials = new { login, password = "Password123!" };

        var register = await client.PostAsJsonAsync("/api/auth/register", credentials);
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", credentials);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var body = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));

        return token!;
    }
}
