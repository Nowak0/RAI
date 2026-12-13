using TransitRadar.Domain.Entities;

namespace TransitRadar.Application.Abstractions;

public interface IPasswordHasherService
{
    string HashPassword(string password);
    bool VerifyPassword(string passwordHash, string providedPassword);
}

public sealed record JwtAccessToken(string Token, DateTime ExpiresAtUtc);

public interface IJwtTokenGenerator
{
    JwtAccessToken GenerateToken(User user);
}
