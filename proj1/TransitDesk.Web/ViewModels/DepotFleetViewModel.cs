using TransitDesk.Core.Domain;

namespace TransitDesk.Web.ViewModels;

public record DepotFleetViewModel(
    string DepotName,
    TractionType? TractionType,
    IReadOnlyList<Vehicle> Vehicles);