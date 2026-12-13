using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TransitRadar.Application.Abstractions;
using TransitRadar.Application.Exceptions;
using TransitRadar.Application.Ztm;

namespace TransitRadar.Infrastructure.Ztm;

public sealed class CachedZtmDataProvider : IZtmDataProvider
{
    public const string HttpClientName = "ztm";
    private const string StopsCacheKey = "ztm:stops";
    private const string VehiclesCacheKey = "ztm:vehicles";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _memoryCache;
    private readonly ZtmOptions _options;
    private readonly ILogger<CachedZtmDataProvider> _logger;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

    public CachedZtmDataProvider(
        IHttpClientFactory httpClientFactory,
        IMemoryCache memoryCache,
        IOptions<ZtmOptions> options,
        ILogger<CachedZtmDataProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _memoryCache = memoryCache;
        _options = options.Value;
        _logger = logger;
    }

    public Task<IReadOnlyList<ZtmStop>> GetStopsAsync(CancellationToken ct = default) =>
        GetOrFetchAsync(StopsCacheKey, TimeSpan.FromHours(_options.StopsCacheHours), LoadStopsFromFileOrNetworkAsync, ct);

    public Task<IReadOnlyList<ZtmVehicle>> GetVehiclesAsync(CancellationToken ct = default) =>
        GetOrFetchAsync(
            VehiclesCacheKey,
            TimeSpan.FromSeconds(_options.GpsCacheSeconds),
            async token => ZtmJsonParser.ParseVehicles(await FetchFirstAvailableAsync(new[] { _options.GpsPositionsUrl }, token)),
            ct);

    public Task<IReadOnlyList<ZtmDeparture>> GetDeparturesAsync(int stopId, CancellationToken ct = default)
    {
        var urls = _options.DeparturesUrls
            .Select(url => url.Replace(ZtmOptions.StopIdPlaceholder, stopId.ToString(CultureInfo.InvariantCulture)))
            .ToArray();

        return GetOrFetchAsync(
            $"ztm:departures:{stopId}",
            TimeSpan.FromSeconds(_options.DeparturesCacheSeconds),
            async token => ZtmJsonParser.ParseDepartures(await FetchFirstAvailableAsync(urls, token)),
            ct);
    }

    private async Task<IReadOnlyList<T>> GetOrFetchAsync<T>(
        string cacheKey,
        TimeSpan timeToLive,
        Func<CancellationToken, Task<IReadOnlyList<T>>> fetch,
        CancellationToken ct)
    {
        if (_memoryCache.TryGetValue(cacheKey, out IReadOnlyList<T>? cached) && cached is not null)
        {
            return cached;
        }

        var gate = _locks.GetOrAdd(cacheKey, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);

        try
        {
            if (_memoryCache.TryGetValue(cacheKey, out cached) && cached is not null)
            {
                return cached;
            }

            var fresh = await fetch(ct);
            _memoryCache.Set(cacheKey, fresh, timeToLive);
            return fresh;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<IReadOnlyList<ZtmStop>> LoadStopsFromFileOrNetworkAsync(CancellationToken ct)
    {
        var file = new FileInfo(_options.StopsFileCachePath);
        var fileTtl = TimeSpan.FromHours(_options.StopsCacheHours);

        if (file.Exists && DateTime.UtcNow - file.LastWriteTimeUtc < fileTtl)
        {
            var fromFile = await TryReadStopsFileAsync(file, ct);

            if (fromFile is not null)
            {
                _logger.LogInformation("Słownik przystanków wczytany z pamięci plikowej ({Count} pozycji).", fromFile.Count);
                return fromFile;
            }
        }

        var date = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var urls = _options.StopsUrls.Select(url => url.Replace(ZtmOptions.DatePlaceholder, date)).ToArray();

        try
        {
            using var document = await FetchDocumentAsync(urls, ct);
            var stops = ZtmJsonParser.ParseStops(document.RootElement);
            await WriteStopsFileAsync(file, document, ct);
            _logger.LogInformation("Słownik przystanków pobrany z ZTM ({Count} pozycji).", stops.Count);
            return stops;
        }
        catch (ExternalServiceUnavailableException) when (file.Exists)
        {
            var stale = await TryReadStopsFileAsync(file, ct);

            if (stale is null)
            {
                throw;
            }

            _logger.LogWarning("ZTM niedostępny – używam przeterminowanej kopii słownika przystanków z {Date}.", file.LastWriteTimeUtc);
            return stale;
        }
    }

    private async Task<IReadOnlyList<ZtmStop>?> TryReadStopsFileAsync(FileInfo file, CancellationToken ct)
    {
        try
        {
            await using var stream = file.OpenRead();
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            return ZtmJsonParser.ParseStops(document.RootElement);
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            _logger.LogWarning(ex, "Nie udało się odczytać pliku cache przystanków {Path}.", file.FullName);
            return null;
        }
    }

    private async Task WriteStopsFileAsync(FileInfo file, JsonDocument document, CancellationToken ct)
    {
        try
        {
            file.Directory?.Create();
            var temporaryPath = file.FullName + ".tmp";

            await using (var stream = File.Create(temporaryPath))
            await using (var writer = new Utf8JsonWriter(stream))
            {
                document.WriteTo(writer);
                await writer.FlushAsync(ct);
            }

            File.Move(temporaryPath, file.FullName, overwrite: true);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Nie udało się zapisać pliku cache przystanków {Path}.", file.FullName);
        }
    }

    private async Task<JsonElement> FetchFirstAvailableAsync(IReadOnlyList<string> urls, CancellationToken ct)
    {
        using var document = await FetchDocumentAsync(urls, ct);
        return document.RootElement.Clone();
    }

    private async Task<JsonDocument> FetchDocumentAsync(IReadOnlyList<string> urls, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        Exception? lastError = null;

        foreach (var url in urls)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(_options.RequestTimeoutSeconds));

            try
            {
                using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);

                if (!response.IsSuccessStatusCode)
                {
                    lastError = new HttpRequestException($"ZTM zwrócił {(int)response.StatusCode} dla {url}.");
                    _logger.LogWarning("ZTM zwrócił {Status} dla {Url}.", (int)response.StatusCode, url);
                    continue;
                }

                await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
                return await JsonDocument.ParseAsync(stream, cancellationToken: timeout.Token);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
            {
                lastError = ex;
                _logger.LogWarning("Źródło ZTM {Url} niedostępne: {Message}", url, ex.Message);
            }
        }

        throw new ExternalServiceUnavailableException("Serwery ZTM Gdańsk są chwilowo niedostępne.", lastError);
    }
}
