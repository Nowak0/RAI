using AutoMapper;
using MediatR;
using TransitRadar.Application.Abstractions;
using TransitRadar.Application.DTOs;

namespace TransitRadar.Application.Ztm.Queries;

public sealed record GetStopDeparturesQuery(int StopId) : IRequest<IReadOnlyList<DepartureDto>>;

public sealed class GetStopDeparturesQueryHandler : IRequestHandler<GetStopDeparturesQuery, IReadOnlyList<DepartureDto>>
{
    private readonly IZtmDataProvider _ztmDataProvider;
    private readonly IMapper _mapper;

    public GetStopDeparturesQueryHandler(IZtmDataProvider ztmDataProvider, IMapper mapper)
    {
        _ztmDataProvider = ztmDataProvider;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<DepartureDto>> Handle(GetStopDeparturesQuery request, CancellationToken ct)
    {
        var departures = await _ztmDataProvider.GetDeparturesAsync(request.StopId, ct);
        return _mapper.Map<List<DepartureDto>>(departures);
    }
}
