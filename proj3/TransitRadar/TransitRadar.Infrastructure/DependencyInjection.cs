using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TransitRadar.Application.Abstractions;
using TransitRadar.Domain.Entities;
using TransitRadar.Domain.Interfaces;
using TransitRadar.Infrastructure.Persistence;
using TransitRadar.Infrastructure.Persistence.Repositories;
using TransitRadar.Infrastructure.Security;
using TransitRadar.Infrastructure.Ztm;

namespace TransitRadar.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("TransitRadar") ?? "Data Source=transitradar.db";

        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IUserRepository, EfUserRepository>();
        services.AddScoped<IWatchpointRepository, EfWatchpointRepository>();

        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .Validate(s => Encoding.UTF8.GetByteCount(s.Key) >= JwtSettings.MinKeyBytes,
                $"Klucz {JwtSettings.SectionName}:Key musi mieć co najmniej {JwtSettings.MinKeyBytes} bajty (ustaw go w User Secrets lub zmiennej środowiskowej).")
            .ValidateOnStart();

        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddSingleton<IPasswordHasherService, PasswordHasherService>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        services.AddOptions<ZtmOptions>().Bind(configuration.GetSection(ZtmOptions.SectionName));
        services.AddMemoryCache();
        services.AddHttpClient(CachedZtmDataProvider.HttpClientName, client =>
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd("TransitRadar-Lab/1.0");
            client.Timeout = TimeSpan.FromSeconds(60);
        });
        services.AddSingleton<IZtmDataProvider, CachedZtmDataProvider>();

        return services;
    }
}
