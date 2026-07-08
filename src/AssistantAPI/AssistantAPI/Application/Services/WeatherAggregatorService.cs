using AssistantAPI.Application.DTOs;
using AssistantAPI.Infrastructure.Cache;
using AssistantAPI.Infrastructure.ExternalApis.OpenMeteo;
using AssistantAPI.Infrastructure.ExternalApis.OpenWeatherMap;

namespace AssistantAPI.Application.Services;

public class WeatherAggregatorService : IWeatherAggregatorService
{
    private const string CurrentKey = "weather:current:londrina";
    private const string ForecastKey = "weather:forecast:londrina";
    private static readonly TimeSpan CurrentTtl = TimeSpan.FromSeconds(600);
    private static readonly TimeSpan ForecastTtl = TimeSpan.FromSeconds(1800);

    private readonly ICacheService _cache;
    private readonly IOpenMeteoClient _openMeteo;
    private readonly IOpenWeatherMapClient _openWeatherMap;
    private readonly ILogger<WeatherAggregatorService> _logger;

    public WeatherAggregatorService(
        ICacheService cache,
        IOpenMeteoClient openMeteo,
        IOpenWeatherMapClient openWeatherMap,
        ILogger<WeatherAggregatorService> logger)
    {
        _cache = cache;
        _openMeteo = openMeteo;
        _openWeatherMap = openWeatherMap;
        _logger = logger;
    }

    public async Task<CurrentWeatherResponse> GetCurrentWeatherAsync()
    {
        var cached = await _cache.GetAsync<CurrentWeatherResponse>(CurrentKey);
        if (cached is not null)
            return cached;

        return await RefreshCurrentAsync();
    }

    public async Task<CurrentWeatherResponse> RefreshCurrentAsync()
    {
        // Open-Meteo is the primary source (no key, no rate limit).
        // OpenWeatherMap is the fallback when Open-Meteo is unavailable.
        CurrentWeatherResponse current;
        try
        {
            current = await _openMeteo.GetCurrentAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Open-Meteo current weather failed; trying OpenWeatherMap");
            current = await _openWeatherMap.GetCurrentAsync()
                ?? throw new InvalidOperationException("No weather provider available");
        }

        await _cache.SetAsync(CurrentKey, current, CurrentTtl);
        return current;
    }

    public async Task<WeatherForecastResponse> GetForecastAsync()
    {
        var cached = await _cache.GetAsync<WeatherForecastResponse>(ForecastKey);
        if (cached is not null)
            return cached;

        var forecast = await _openMeteo.GetForecastAsync();
        await _cache.SetAsync(ForecastKey, forecast, ForecastTtl);
        return forecast;
    }
}
