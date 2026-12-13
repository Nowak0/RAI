using AutoMapper;
using MediatR;
using TransitRadar.Application.Abstractions;
using TransitRadar.Application.DTOs;
using TransitRadar.Application.Exceptions;

namespace TransitRadar.Application.Ztm.Queries;

public sealed record GetVehiclePositionQuery(int VehicleId) : IRequest<VehicleDto>;

public sealed class GetVehiclePositionQueryHandler : IRequestHandler<GetVehiclePositionQuery, VehicleDto>
{
    private readonly IZtmDataProvider _ztmDataProvider;
    private readonly IMapper _mapper;

    public GetVehiclePositionQueryHandler(IZtmDataProvider ztmDataProvider, IMapper mapper)
    {
        _ztmDataProvider = ztmDataProvider;
        _mapper = mapper;
    }

    public async Task<VehicleDto> Handle(GetVehiclePositionQuery request, CancellationToken ct)
    {
        var vehicles = await _ztmDataProvider.GetVehiclesAsync(ct);
        var vehicle = vehicles.FirstOrDefault(v => v.VehicleId == request.VehicleId)
            ?? throw new NotFoundException($"Pojazd {request.VehicleId} nie nadaje obecnie pozycji GPS.");

        return _mapper.Map<VehicleDto>(vehicle);
    }
}
