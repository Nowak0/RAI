using TransitRadar.Application.Abstractions;
using TransitRadar.Application.Ztm;

namespace TransitRadar.Tests.Fakes;

public sealed class FakeZtmDataProvider : IZtmDataProvider
{
    public static readonly ZtmStop Miszewskiego = new(2019, "Miszewskiego", "Miszewskiego", "01", 54.37585, 18.61515);
    public static readonly ZtmStop Oliwa = new(1475, "Oliwa PKP", "Oliwa PKP", "02", 54.41210, 18.56350);
    public static readonly ZtmStop Gdynia = new(8227, "Dąbrowa Centrum", "Gdynia Dąbrowa Centrum", "04", 54.47340, 18.46509);

    public List<ZtmStop> Stops { get; } = new() { Miszewskiego, Oliwa, Gdynia };

    public List<ZtmVehicle> Vehicles { get; } = new()
    {
        new ZtmVehicle(489, "1024", "12", "Strzyża PKM", 54.37197, 18.62499, 10, 315, -59, DateTime.UtcNow),
        new ZtmVehicle(145592, "2659", "199", "Plac Solidarności", 54.47000, 18.46000, 35, 90, 240, DateTime.UtcNow)
    };

    public Dictionary<int, List<ZtmDeparture>> Departures { get; } = new()
    {
        [2019] = new List<ZtmDeparture>
        {
            new("T1R6", "6", "Jelitkowo", DateTime.UtcNow.AddMinutes(3), DateTime.UtcNow.AddMinutes(7), 240, "1044", 479, "REALTIME"),
            new("T2R12", "12", "Strzyża PKM", DateTime.UtcNow.AddMinutes(5), DateTime.UtcNow.AddMinutes(4), -60, "1024", 489, "REALTIME"),
            new("T3R199", "199", "Plac Solidarności", DateTime.UtcNow.AddMinutes(9), DateTime.UtcNow.AddMinutes(14), 300, "2659", 145592, "REALTIME")
        }
    };

    public Task<IReadOnlyList<ZtmStop>> GetStopsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ZtmStop>>(Stops);

    public Task<IReadOnlyList<ZtmVehicle>> GetVehiclesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ZtmVehicle>>(Vehicles);

    public Task<IReadOnlyList<ZtmDeparture>> GetDeparturesAsync(int stopId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ZtmDeparture>>(Departures.GetValueOrDefault(stopId) ?? new List<ZtmDeparture>());
}
