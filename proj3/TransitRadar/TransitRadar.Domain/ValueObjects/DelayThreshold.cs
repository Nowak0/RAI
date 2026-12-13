using TransitRadar.Domain.Exceptions;

namespace TransitRadar.Domain.ValueObjects;

public sealed record DelayThreshold
{
    public const int MinSeconds = 0;
    public const int MaxSeconds = 3600;

    public int Seconds { get; }

    public DelayThreshold(int seconds)
    {
        if (seconds < MinSeconds || seconds > MaxSeconds)
        {
            throw new DomainValidationException($"Próg opóźnienia musi mieścić się w przedziale {MinSeconds}–{MaxSeconds} s.");
        }

        Seconds = seconds;
    }

    public bool IsExceededBy(int actualDelaySeconds) => actualDelaySeconds > Seconds;
}
