namespace TransitDesk.Core.Domain;

public class Vehicle
{
    public required int SideNumber { get; init; }
    public required string ModelName { get; init; }
    public required string DepotName { get; init; }
    public required TractionType TractionType { get; init; }
    public int ProductionYear { get; init; }
    public int Capacity { get; init; }
    public bool IsLowFloor { get; init; }
    public ServiceStatus ServiceStatus { get; init; }
}