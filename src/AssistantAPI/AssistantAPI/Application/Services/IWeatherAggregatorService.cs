using AssistantAPI.Application.DTOs;

namespace AssistantAPI.Application.Services;

public interface IWeatherAggregatorService
{
    Task<CurrentWeatherResponse> GetCurrentWeatherAsync();
    Task<WeatherForecastResponse> GetForecastAsync();
    Task<CurrentWeatherResponse> RefreshCurrentAsync();
}
