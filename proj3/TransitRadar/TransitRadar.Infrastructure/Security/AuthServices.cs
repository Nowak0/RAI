using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TransitRadar.Application.Abstractions;
using TransitRadar.Domain.Entities;

namespace TransitRadar.Infrastructure.Security;

public sealed class PasswordHasherService : IPasswordHasherService
{
    private static readonly User UnusedUserContext = null!;

    private readonly IPasswordHasher<User> _hasher;

    public PasswordHasherService(IPasswordHasher<User> hasher) => _hasher = hasher;

    public string HashPassword(string password) =>
        _hasher.HashPassword(UnusedUserContext, password);

    public bool VerifyPassword(string passwordHash, string providedPassword) =>
        _hasher.VerifyHashedPassword(UnusedUserContext, passwordHash, providedPassword)
            != PasswordVerificationResult.Failed;
}

public sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtSettings _settings;

    public JwtTokenGenerator(IOptions<JwtSettings> settings) => _settings = settings.Value;

    public JwtAccessToken GenerateToken(User user)
    {
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(_settings.ExpirationMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName.Value),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(JwtRegisteredClaimNames.Iat, new DateTimeOffset(now).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        return new JwtAccessToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
