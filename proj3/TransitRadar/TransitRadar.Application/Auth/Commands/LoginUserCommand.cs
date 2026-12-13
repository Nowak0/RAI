using AutoMapper;
using MediatR;
using TransitRadar.Application.Abstractions;
using TransitRadar.Application.DTOs;
using TransitRadar.Domain.Exceptions;
using TransitRadar.Domain.Interfaces;
using TransitRadar.Domain.ValueObjects;

namespace TransitRadar.Application.Auth.Commands;

public sealed record LoginUserCommand(string Login, string Password) : IRequest<LoginResponseDto?>;

public sealed class LoginUserCommandHandler : IRequestHandler<LoginUserCommand, LoginResponseDto?>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IMapper _mapper;

    public LoginUserCommandHandler(
        IUserRepository userRepository,
        IPasswordHasherService passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IMapper mapper)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _mapper = mapper;
    }

    public async Task<LoginResponseDto?> Handle(LoginUserCommand request, CancellationToken ct)
    {
        if (!TryCreateUserName(request.Login, out var userName) || string.IsNullOrEmpty(request.Password))
        {
            return null;
        }

        var user = await _userRepository.FindByUserNameAsync(userName, ct);

        if (user is null || !_passwordHasher.VerifyPassword(user.PasswordHash, request.Password))
        {
            return null;
        }

        user.RegisterLogon();
        await _userRepository.UpdateAsync(user, ct);

        var accessToken = _jwtTokenGenerator.GenerateToken(user);

        return new LoginResponseDto(accessToken.Token, accessToken.ExpiresAtUtc, _mapper.Map<AuthUserDto>(user));
    }

    private static bool TryCreateUserName(string login, out UserName userName)
    {
        try
        {
            userName = new UserName(login);
            return true;
        }
        catch (DomainValidationException)
        {
            userName = null!;
            return false;
        }
    }
}
