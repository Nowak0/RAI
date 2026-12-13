namespace TransitRadar.Infrastructure.Security;

public sealed class JwtSettings
{
    public const string SectionName = "JwtAuthentication";
    public const int MinKeyBytes = 32;

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "https://localhost:7081/";
    public string Audience { get; set; } = "https://localhost:7081/";
    public int ExpirationMinutes { get; set; } = 120;
}
