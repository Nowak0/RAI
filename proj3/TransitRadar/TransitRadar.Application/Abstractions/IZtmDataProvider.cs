using TransitRadar.Application.Ztm;

namespace TransitRadar.Application.Abstractions;

public interface IZtmDataProvider
{
    Task<IReadOnlyList<ZtmStop>> GetStopsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ZtmVehicle>> GetVehiclesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ZtmDeparture>> GetDeparturesAsync(int stopId, CancellationToken ct = default);
}
