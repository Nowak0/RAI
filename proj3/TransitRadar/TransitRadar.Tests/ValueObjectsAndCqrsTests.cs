using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using TransitRadar.Application.Abstractions;
using TransitRadar.Application.Auth.Commands;
using TransitRadar.Application.Exceptions;
using TransitRadar.Application.Mappings;
using TransitRadar.Application.Watchpoints.Commands;
using TransitRadar.Application.Watchpoints.Queries;
using TransitRadar.Application.Ztm.Queries;
using TransitRadar.Domain.Entities;
using TransitRadar.Domain.Exceptions;
using TransitRadar.Domain.ValueObjects;
using TransitRadar.Tests.Fakes;

namespace TransitRadar.Tests;

public class ValueObjectsAndCqrsTests
{
    private static readonly IMapper Mapper = new MapperConfiguration(
        cfg => cfg.AddProfile<TransitRadarMappingProfile>(),
        NullLoggerFactory.Instance).CreateMapper();

    [Fact]
    public void MappingProfile_IsValid()
    {
        Mapper.ConfigurationProvider.AssertConfigurationIsValid();
    }

    [Fact]
    public void UserName_TrimsAndLowercases_AndComparesByValue()
    {
        var first = new UserName("  Student_ETI ");
        var second = new UserName("student_eti");

        Assert.Equal("student_eti", first.Value);
        Assert.Equal(first, second);
        Assert.True(first == second);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("   ")]
    [InlineData("jan kowalski")]
    [InlineData("abcdefghijklmnopqrstuvwxyzabcdefghijklmnopqrstuvwxyz")]
    public void UserName_RejectsInvalidValues(string login)
    {
        Assert.Throws<DomainValidationException>(() => new UserName(login));
    }

    [Fact]
    public void GeoCoordinates_AcceptsTricityAndComparesStructurally()
    {
        var first = new GeoCoordinates(54.37585, 18.61515);
        var second = new GeoCoordinates(54.37585, 18.61515);

        Assert.Equal(first, second);
        Assert.NotEqual(first, new GeoCoordinates(54.41, 18.56));
    }

    [Theory]
    [InlineData(54.09, 18.60)]
    [InlineData(54.81, 18.60)]
    [InlineData(54.40, 18.19)]
    [InlineData(54.40, 19.01)]
    [InlineData(52.2297, 21.0122)]
    public void GeoCoordinates_RejectsPointsOutsideTricity(double lat, double lon)
    {
        Assert.Throws<DomainValidationException>(() => new GeoCoordinates(lat, lon));
    }

    [Theory]
    [InlineData(54.10, 18.20)]
    [InlineData(54.80, 19.00)]
    public void GeoCoordinates_AcceptsBoundaryValues(double lat, double lon)
    {
        var coordinates = new GeoCoordinates(lat, lon);

        Assert.Equal(lat, coordinates.Lat);
        Assert.Equal(lon, coordinates.Lon);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3601)]
    public void DelayThreshold_RejectsValuesOutsideRange(int seconds)
    {
        Assert.Throws<DomainValidationException>(() => new DelayThreshold(seconds));
    }

    [Fact]
    public void DelayThreshold_IsExceededOnlyByGreaterDelay()
    {
        var threshold = new DelayThreshold(180);

        Assert.False(threshold.IsExceededBy(-120));
        Assert.False(threshold.IsExceededBy(180));
        Assert.True(threshold.IsExceededBy(181));
        Assert.Equal(new DelayThreshold(180), threshold);
    }

    [Fact]
    public void BoundingBox_ContainsInclusiveEdges_AndRejectsInvertedRange()
    {
        var box = new BoundingBox(54.36, 54.38, 18.60, 18.63);

        Assert.True(box.Contains(54.36, 18.60));
        Assert.True(box.Contains(54.38, 18.63));
        Assert.False(box.Contains(54.381, 18.61));
        Assert.Throws<DomainValidationException>(() => new BoundingBox(54.5, 54.3, 18.6, 18.7));
    }

    [Fact]
    public async Task GetMapViewportQuery_ReturnsOnlyStopsAndVehiclesInsideBoundingBox()
    {
        var handler = new GetMapViewportQueryHandler(new FakeZtmDataProvider(), Mapper);

        var result = await handler.Handle(new GetMapViewportQuery(54.36, 54.38, 18.60, 18.63), CancellationToken.None);

        var stop = Assert.Single(result.Stops);
        Assert.Equal(2019, stop.StopId);
        var vehicle = Assert.Single(result.Vehicles);
        Assert.Equal(489, vehicle.VehicleId);
        Assert.False(result.IsStopListTruncated);
    }

    [Fact]
    public async Task GetMapViewportQuery_CanSkipVehicles()
    {
        var handler = new GetMapViewportQueryHandler(new FakeZtmDataProvider(), Mapper);

        var result = await handler.Handle(new GetMapViewportQuery(54.0, 55.0, 18.0, 19.0, IncludeVehicles: false), CancellationToken.None);

        Assert.Equal(3, result.Stops.Count);
        Assert.Empty(result.Vehicles);
    }

    [Fact]
    public async Task RegisterUserCommand_RejectsDuplicateLoginAndShortPassword()
    {
        var repository = new InMemoryUserRepository();
        var handler = new RegisterUserCommandHandler(repository, new PlainTextHasher(), Mapper);

        var created = await handler.Handle(new RegisterUserCommand("Goluch", "Password123!"), CancellationToken.None);

        Assert.Equal("goluch", created.Login);
        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new RegisterUserCommand(" GOLUCH ", "Password123!"), CancellationToken.None));
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            handler.Handle(new RegisterUserCommand("inny", "123"), CancellationToken.None));
    }

    [Fact]
    public async Task GetUserWatchpointsWithLiveDelays_FiltersLinesAndFlagsExceededThreshold()
    {
        var userId = Guid.NewGuid();
        var repository = new InMemoryWatchpointRepository();
        var ztm = new FakeZtmDataProvider();
        await repository.AddAsync(new Watchpoint(
            Guid.NewGuid(), userId, 2019, "Powrót z Wydziału ETI",
            new GeoCoordinates(54.37585, 18.61515), new DelayThreshold(180), new[] { "6", "12" }));

        var handler = new GetUserWatchpointsWithLiveDelaysQueryHandler(repository, ztm, Mapper);
        var result = await handler.Handle(new GetUserWatchpointsWithLiveDelaysQuery(userId), CancellationToken.None);

        var board = Assert.Single(result);
        Assert.Equal("Miszewskiego", board.StopName);
        Assert.True(board.IsLiveDataAvailable);
        Assert.Equal(new[] { "6", "12" }, board.Departures.Select(d => d.RouteShortName).OrderByDescending(r => r));
        Assert.True(board.Departures.Single(d => d.RouteShortName == "6").IsAlertExceeded);
        Assert.False(board.Departures.Single(d => d.RouteShortName == "12").IsAlertExceeded);
        Assert.Equal(1, board.AlertCount);
    }

    [Fact]
    public async Task CreateWatchpointCommand_TakesCoordinatesFromZtmDictionary_AndRejectsDuplicates()
    {
        var userId = Guid.NewGuid();
        var repository = new InMemoryWatchpointRepository();
        var handler = new CreateWatchpointCommandHandler(repository, new FakeZtmDataProvider(), Mapper);

        var created = await handler.Handle(
            new CreateWatchpointCommand(userId, 2019, "Uczelnia", 120, new[] { "199 " }, 54.5, 18.5),
            CancellationToken.None);

        Assert.Equal(54.37585, created.Lat);
        Assert.Equal(new[] { "199" }, created.FilteredLines);
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateWatchpointCommand(userId, 2019, "Duplikat", 120, null, null, null), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new CreateWatchpointCommand(userId, 999999, "Brak", 120, null, null, null), CancellationToken.None));
    }

    private sealed class PlainTextHasher : IPasswordHasherService
    {
        public string HashPassword(string password) => "hash:" + password;

        public bool VerifyPassword(string passwordHash, string providedPassword) => passwordHash == "hash:" + providedPassword;
    }
}
