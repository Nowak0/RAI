using TransitRadar.Domain.Exceptions;

namespace TransitRadar.Domain.ValueObjects;

public sealed record UserName
{
    public const int MinLength = 3;
    public const int MaxLength = 50;

    public string Value { get; }

    public UserName(string value)
    {
        var normalized = (value ?? string.Empty).Trim().ToLowerInvariant();

        if (normalized.Length < MinLength || normalized.Length > MaxLength)
        {
            throw new DomainValidationException($"Login musi mieć od {MinLength} do {MaxLength} znaków.");
        }

        if (normalized.Any(char.IsWhiteSpace))
        {
            throw new DomainValidationException("Login nie może zawierać białych znaków.");
        }

        Value = normalized;
    }

    public override string ToString() => Value;
}
