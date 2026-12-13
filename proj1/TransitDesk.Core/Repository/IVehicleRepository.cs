using TransitDesk.Core.Domain;

namespace TransitDesk.Core.Repository;

public interface IVehicleRepository
{
    IReadOnlyList<Vehicle> GetAll();
    IReadOnlyList<Vehicle> GetByDepot(string depotName, TractionType? tractionType = null);
    Vehicle? FindBySideNumber(int sideNumber);
    bool TryAdd(Vehicle vehicle);
}