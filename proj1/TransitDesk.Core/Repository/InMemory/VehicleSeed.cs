using TransitDesk.Core.Domain;

namespace TransitDesk.Core.Repository.InMemory;

internal static class VehicleSeed
{
    public static IEnumerable<Vehicle> Create() =>
    [
        new Vehicle
        {
            SideNumber = 1001, ModelName = "Test Model1", DepotName = "Wrzeszcz", TractionType = TractionType.Tram,
            ProductionYear = 2015, Capacity = 220, IsLowFloor = true, ServiceStatus = ServiceStatus.Active
        },
        new Vehicle
        {
            SideNumber = 1045, ModelName = "Test Model2", DepotName = "Wrzeszcz", TractionType = TractionType.Tram,
            ProductionYear = 1988, Capacity = 125, IsLowFloor = false, ServiceStatus = ServiceStatus.Withdrawn
        },
        new Vehicle
        {
            SideNumber = 2072, ModelName = "Test Model3", DepotName = "Wrzeszcz", TractionType = TractionType.Bus,
            ProductionYear = 2019, Capacity = 90, IsLowFloor = true, ServiceStatus = ServiceStatus.Active
        },
        new Vehicle
        {
            SideNumber = 2310, ModelName = "Test Model4", DepotName = "Hucisko",
            TractionType = TractionType.Bus,
            ProductionYear = 2017, Capacity = 95, IsLowFloor = true, ServiceStatus = ServiceStatus.InMaintenance
        },
        new Vehicle
        {
            SideNumber = 2455, ModelName = "Test Model5", DepotName = "Hucisko", TractionType = TractionType.Bus,
            ProductionYear = 2021, Capacity = 150, IsLowFloor = true, ServiceStatus = ServiceStatus.Active
        }
    ];
}