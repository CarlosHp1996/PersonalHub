using System.Globalization;
using System.Text.Json.Serialization;
using AssistantAPI.Application.DTOs;
using Microsoft.Extensions.Options;

namespace AssistantAPI.Infrastructure.ExternalApis.OpenWeatherMap;

public interface IOpenWeatherMapClient
{
    /// <summary>Current conditions. Returns null when no API key is configured or on error.</summary>
    Task<CurrentWeatherResponse?> GetCurrentAsync();
}

public class OpenWeatherMapClient : IOpenWeatherMapClient
{
    private readonly HttpClient _http;
    private readonly ExternalApisOptions _options;

    public OpenWeatherMapClient(HttpClient http, IOptions<ExternalApisOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public async Task<CurrentWeatherResponse?> GetCurrentAsync()
    {
        if (string.IsNullOrWhiteSpace(_options.OpenWeatherMapKey))
            return null;

        var lat = _options.WeatherLatitude.ToString(CultureInfo.InvariantCulture);
        var lon = _options.WeatherLongitude.ToString(CultureInfo.InvariantCulture);
        var url = $"/data/2.5/weather?lat={lat}&lon={lon}&units=metric&lang=pt_br&appid={_options.OpenWeatherMapKey}";

        var data = await _http.GetFromJsonAsync<OwmResponse>(url);
        if (data?.Main is null)
            return null;

        var condition = data.Weather?.FirstOrDefault()?.Description ?? "Desconhecido";
        return new CurrentWeatherResponse(
            City: _options.WeatherCity,
            TemperatureC: data.Main.Temp,
            Condition: condition,
            Humidity: data.Main.Humidity,
            WindSpeedKmh: (data.Wind?.Speed ?? 0) * 3.6, // m/s -> km/h
            UpdatedAt: DateTime.UtcNow);
    }

    private record OwmResponse(
        [property: JsonPropertyName("main")] MainBlock? Main,
        [property: JsonPropertyName("weather")] List<WeatherBlock>? Weather,
        [property: JsonPropertyName("wind")] WindBlock? Wind);

    private record MainBlock(
        [property: JsonPropertyName("temp")] double Temp,
        [property: JsonPropertyName("humidity")] int Humidity);

    private record WeatherBlock(
        [property: JsonPropertyName("description")] string Description);

    private record WindBlock(
        [property: JsonPropertyName("speed")] double Speed);
}
