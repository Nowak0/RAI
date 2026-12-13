using TransitRadar.Domain.Exceptions;
using TransitRadar.Domain.ValueObjects;

namespace TransitRadar.Domain.Entities;

public class Watchpoint
{
    public const int MaxLabelLength = 100;
    public const int MaxFilteredLines = 30;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public int StopId { get; private set; }
    public string CustomLabel { get; private set; }
    public GeoCoordinates Coordinates { get; private set; }
    public DelayThreshold DelayThreshold { get; private set; }
    public IReadOnlyList<string> FilteredLines { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Watchpoint()
    {
        CustomLabel = string.Empty;
        Coordinates = null!;
        DelayThreshold = null!;
        FilteredLines = Array.Empty<string>();
    }

    public Watchpoint(
        Guid id,
        Guid userId,
        int stopId,
        string customLabel,
        GeoCoordinates coordinates,
        DelayThreshold delayThreshold,
        IEnumerable<string>? filteredLines)
    {
        if (stopId <= 0)
        {
            throw new DomainValidationException("Identyfikator przystanku musi być liczbą dodatnią.");
        }

        Id = id;
        UserId = userId;
        StopId = stopId;
        CustomLabel = NormalizeLabel(customLabel);
        Coordinates = coordinates;
        DelayThreshold = delayThreshold;
        FilteredLines = NormalizeLines(filteredLines);
        CreatedAt = DateTime.UtcNow;
    }

    public bool BelongsTo(Guid userId) => UserId == userId;

    public void Rename(string customLabel) => CustomLabel = NormalizeLabel(customLabel);

    public void ChangeDelayThreshold(DelayThreshold delayThreshold) => DelayThreshold = delayThreshold;

    public void ChangeFilteredLines(IEnumerable<string>? filteredLines) => FilteredLines = NormalizeLines(filteredLines);

    public bool IsLineObserved(string routeShortName) =>
        FilteredLines.Count == 0 ||
        FilteredLines.Contains(routeShortName.Trim().ToUpperInvariant());

    private static string NormalizeLabel(string customLabel)
    {
        var trimmed = (customLabel ?? string.Empty).Trim();

        if (trimmed.Length == 0 || trimmed.Length > MaxLabelLength)
        {
            throw new DomainValidationException($"Etykieta punktu musi mieć od 1 do {MaxLabelLength} znaków.");
        }

        return trimmed;
    }

    private static IReadOnlyList<string> NormalizeLines(IEnumerable<string>? filteredLines)
    {
        var lines = (filteredLines ?? Enumerable.Empty<string>())
            .Select(line => (line ?? string.Empty).Trim().ToUpperInvariant())
            .Where(line => line.Length > 0)
            .Distinct()
            .ToArray();

        if (lines.Length > MaxFilteredLines)
        {
            throw new DomainValidationException($"Można obserwować maksymalnie {MaxFilteredLines} linii.");
        }

        if (lines.Any(line => line.Length > 10 || line.Contains(',')))
        {
            throw new DomainValidationException("Numer linii może mieć maksymalnie 10 znaków i nie może zawierać przecinka.");
        }

        return lines;
    }
}
