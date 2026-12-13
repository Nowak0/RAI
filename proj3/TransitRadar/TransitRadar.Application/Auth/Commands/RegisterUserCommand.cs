using AutoMapper;
using MediatR;
using TransitRadar.Application.Abstractions;
using TransitRadar.Application.DTOs;
using TransitRadar.Application.Exceptions;
using TransitRadar.Domain.Entities;
using TransitRadar.Domain.Interfaces;
using TransitRadar.Domain.ValueObjects;

namespace TransitRadar.Application.Auth.Commands;

public sealed record RegisterUserCommand(string Login, string Password) : IRequest<AuthUserDto>;

public sealed class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, AuthUserDto>
{
    public const int MinPasswordLength = 6;

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IMapper _mapper;

    public RegisterUserCommandHandler(
        IUserRepository userRepository,
        IPasswordHasherService passwordHasher,
        IMapper mapper)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _mapper = mapper;
    }

    public async Task<AuthUserDto> Handle(RegisterUserCommand request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < MinPasswordLength)
        {
            throw new RequestValidationException($"Hasło musi mieć co najmniej {MinPasswordLength} znaków.");
        }

        var userName = new UserName(request.Login);

        if (await _userRepository.ExistsAsync(userName, ct))
        {
            throw new ConflictException($"Użytkownik '{userName.Value}' już istnieje.");
        }

        var user = new User(Guid.NewGuid(), userName, _passwordHasher.HashPassword(request.Password));
        await _userRepository.AddAsync(user, ct);

        return _mapper.Map<AuthUserDto>(user);
    }
}
