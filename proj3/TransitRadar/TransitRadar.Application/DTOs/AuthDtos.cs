namespace TransitRadar.Application.DTOs;

public sealed record AuthRequestDto(string Login, string Password);

public sealed record AuthUserDto(Guid Id, string Login, DateTime LastLogonDate);

public sealed record LoginResponseDto(string Token, DateTime ExpiresAt, AuthUserDto User);
