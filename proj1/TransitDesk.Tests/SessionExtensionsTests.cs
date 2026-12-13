using System.Diagnostics.CodeAnalysis;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using TransitDesk.Core.Domain;
using TransitDesk.Web.Extensions;

namespace TransitDesk.Tests;

public class SessionExtensionsTests
{
    private const string Key = "Vehicles";
    private readonly InMemorySession _session = new();

    [Fact]
    public void SetObject_ThenGetObject_RoundTripsVehicleListWithoutDataLoss()
    {
        var vehicles = new List<Vehicle>
        {
            new()
            {
                SideNumber = 1001, ModelName = "Test Model", DepotName = "Wrzeszcz", TractionType = TractionType.Tram,
                ProductionYear = 2015, Capacity = 220, IsLowFloor = true, ServiceStatus = ServiceStatus.Active
            },
            new()
            {
                SideNumber = 1045, ModelName = "Test Model2", DepotName = "Wrzeszcz", TractionType = TractionType.Tram,
                ProductionYear = 1988, Capacity = 125, IsLowFloor = false, ServiceStatus = ServiceStatus.Withdrawn
            }
        };
        
        _session.SetObject(Key, vehicles);
        var restored = _session.GetObject<List<Vehicle>>(Key);

        restored.Should().NotBeSameAs(vehicles);
        restored.Should().BeEquivalentTo(vehicles, options => options.WithStrictOrdering());
    }

    [Fact]
    public void GetObject_MissingKey_ReturnsNull()
    {
        _session.GetObject<List<Vehicle>>(Key).Should().BeNull();
    }

    private sealed class InMemorySession : ISession
    {
        private readonly Dictionary<string, byte[]> _store = new();
        
        public bool IsAvailable => true;
        public string Id { get; } = Guid.NewGuid().ToString();
        public IEnumerable<string> Keys => _store.Keys;
        
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value) => _store.TryGetValue(key, out value);
        public void Set(string key, byte[] value) => _store[key] = value;
        public void Remove(string key) => _store.Remove(key);
        public void Clear() => _store.Clear();
    }
}