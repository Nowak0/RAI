namespace TransitDesk.Core.Domain;

public class IncidentReport
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string LineNumber { get; init; }
    public required int VehicleSideNumber { get; init; }
    public required string Description { get; init; }
    public required DateTime OccurredAt { get; init; }
    public string? AttachmentFileName { get; init; }
    public DateTime ReportedAtUtc { get; init; } = DateTime.UtcNow;
}