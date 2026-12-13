using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TransitRadar.Application.Abstractions;
using TransitRadar.Tests.Fakes;

namespace TransitRadar.Tests;

public sealed class TransitRadarApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"transitradar-tests-{Guid.NewGuid():N}.db");

    public FakeZtmDataProvider Ztm { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("JwtAuthentication:Key", "testowy_sekretny_klucz_jwt_minimum_32_znaki_dlugosci!");
        builder.UseSetting("ConnectionStrings:TransitRadar", $"Data Source={_databasePath}");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IZtmDataProvider>();
            services.AddSingleton<IZtmDataProvider>(Ztm);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }
}
