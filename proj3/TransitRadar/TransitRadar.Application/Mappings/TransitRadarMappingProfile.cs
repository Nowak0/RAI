using AutoMapper;
using TransitRadar.Application.DTOs;
using TransitRadar.Application.Ztm;
using TransitRadar.Domain.Entities;

namespace TransitRadar.Application.Mappings;

public sealed class TransitRadarMappingProfile : Profile
{
    public TransitRadarMappingProfile()
    {
        CreateMap<User, AuthUserDto>()
            .ForCtorParam(nameof(AuthUserDto.Login), opt => opt.MapFrom(src => src.UserName.Value));

        CreateMap<Watchpoint, WatchpointDto>()
            .ForCtorParam(nameof(WatchpointDto.Lat), opt => opt.MapFrom(src => src.Coordinates.Lat))
            .ForCtorParam(nameof(WatchpointDto.Lon), opt => opt.MapFrom(src => src.Coordinates.Lon))
            .ForCtorParam(nameof(WatchpointDto.DelayThresholdSeconds), opt => opt.MapFrom(src => src.DelayThreshold.Seconds))
            .ForCtorParam(nameof(WatchpointDto.FilteredLines), opt => opt.MapFrom(src => src.FilteredLines.ToList()));

        CreateMap<Watchpoint, WatchpointWithDeparturesDto>()
            .ForCtorParam(nameof(WatchpointWithDeparturesDto.StopName), opt => opt.MapFrom(_ => (string?)null))
            .ForCtorParam(nameof(WatchpointWithDeparturesDto.Lat), opt => opt.MapFrom(src => src.Coordinates.Lat))
            .ForCtorParam(nameof(WatchpointWithDeparturesDto.Lon), opt => opt.MapFrom(src => src.Coordinates.Lon))
            .ForCtorParam(nameof(WatchpointWithDeparturesDto.DelayThresholdSeconds), opt => opt.MapFrom(src => src.DelayThreshold.Seconds))
            .ForCtorParam(nameof(WatchpointWithDeparturesDto.FilteredLines), opt => opt.MapFrom(src => src.FilteredLines.ToList()))
            .ForCtorParam(nameof(WatchpointWithDeparturesDto.IsLiveDataAvailable), opt => opt.MapFrom(_ => false))
            .ForCtorParam(nameof(WatchpointWithDeparturesDto.AlertCount), opt => opt.MapFrom(_ => 0))
            .ForCtorParam(nameof(WatchpointWithDeparturesDto.Departures), opt => opt.MapFrom(_ => new List<DepartureDto>()));

        CreateMap<ZtmStop, StopDto>()
            .ForCtorParam(nameof(StopDto.Lat), opt => opt.MapFrom(src => src.StopLat))
            .ForCtorParam(nameof(StopDto.Lon), opt => opt.MapFrom(src => src.StopLon));

        CreateMap<ZtmVehicle, VehicleDto>();

        CreateMap<ZtmDeparture, DepartureDto>()
            .ForCtorParam(nameof(DepartureDto.IsAlertExceeded), opt => opt.MapFrom(_ => false));
    }
}
