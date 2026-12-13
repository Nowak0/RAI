using System.Collections.Concurrent;
using TransitDesk.Core.Domain;

namespace TransitDesk.Core.Repository.InMemory;

public class InMemoryVehicleRepository : IVehicleRepository
{
    private readonly ConcurrentDictionary<int, Vehicle> _vehicles =
        new(VehicleSeed.Create().ToDictionary(vehicle => vehicle.SideNumber));

    public IReadOnlyList<Vehicle> GetAll()
    {
        return _vehicles.Values
                    .OrderBy(vehicle => vehicle.SideNumber)
                    .ToList();
    }

    public IReadOnlyList<Vehicle> GetByDepot(string depotName, TractionType? tractionType = null)
    {
        return _vehicles.Values
            .Where(vehicle => string.Equals(vehicle.DepotName, depotName, StringComparison.OrdinalIgnoreCase))
            .Where(vehicle => tractionType is null || vehicle.TractionType == tractionType)
            .OrderBy(vehicle => vehicle.SideNumber)
            .ToList();
    }

    public Vehicle? FindBySideNumber(int sideNumber)
    {
        return _vehicles.GetValueOrDefault(sideNumber);
    }

    public bool TryAdd(Vehicle vehicle)
    {
        return _vehicles.TryAdd(vehicle.SideNumber, vehicle);
    }
}