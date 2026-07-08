using System.Globalization;
using System.Text.Json.Serialization;
using AssistantAPI.Application.DTOs;
using Microsoft.Extensions.Options;

namespace AssistantAPI.Infrastructure.ExternalApis.OpenMeteo;

public interface IOpenMeteoClient
{
    Task<CurrentWeatherResponse> GetCurrentAsync();
    Task<WeatherForecastResponse> GetForecastAsync(int days = 7);
}

public class OpenMeteoClient : IOpenMeteoClient
{
    private readonly HttpClient _http;
    private readonly ExternalApisOptions _options;

    public OpenMeteoClient(HttpClient http, IOptions<ExternalApisOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public async Task<CurrentWeatherResponse> GetCurrentAsync()
    {
        var lat = _options.WeatherLatitude.ToString(CultureInfo.InvariantCulture);
        var lon = _options.WeatherLongitude.ToString(CultureInfo.InvariantCulture);
        var url = $"/v1/forecast?latitude={lat}&longitude={lon}" +
                  "&current=temperature_2m,relative_humidity_2m,weather_code,wind_speed_10m" +
                  "&timezone=America%2FSao_Paulo";

        var data = await _http.GetFromJsonAsync<OpenMeteoResponse>(url)
            ?? throw new InvalidOperationException("Open-Meteo returned no data");
        var current = data.Current ?? throw new InvalidOperationException("Open-Meteo returned no current block");

        return new CurrentWeatherResponse(
            City: _options.WeatherCity,
            TemperatureC: current.Temperature,
            Condition: WeatherCodes.Describe(current.WeatherCode),
            Humidity: (int)Math.Round(current.Humidity),
            WindSpeedKmh: current.WindSpeed,
            UpdatedAt: DateTime.UtcNow);
    }

    public async Task<WeatherForecastResponse> GetForecastAsync(int days = 7)
    {
        var lat = _options.WeatherLatitude.ToString(CultureInfo.InvariantCulture);
        var lon = _options.WeatherLongitude.ToString(CultureInfo.InvariantCulture);
        var url = $"/v1/forecast?latitude={lat}&longitude={lon}" +
                  "&daily=temperature_2m_max,temperature_2m_min" +
                  $"&forecast_days={days}&timezone=America%2FSao_Paulo";

        var data = await _http.GetFromJsonAsync<OpenMeteoResponse>(url)
            ?? throw new InvalidOperationException("Open-Meteo returned no data");
        var daily = data.Daily ?? throw new InvalidOperationException("Open-Meteo returned no daily block");

        var result = new List<ForecastDay>();
        for (var i = 0; i < daily.Time.Count; i++)
        {
            result.Add(new ForecastDay(
                Date: DateOnly.Parse(daily.Time[i], CultureInfo.InvariantCulture),
                TempMaxC: daily.TempMax[i],
                TempMinC: daily.TempMin[i]));
        }

        return new WeatherForecastResponse(_options.WeatherCity, result);
    }

    private record OpenMeteoResponse(
        [property: JsonPropertyName("current")] CurrentBlock? Current,
        [property: JsonPropertyName("daily")] DailyBlock? Daily);

    private record CurrentBlock(
        [property: JsonPropertyName("temperature_2m")] double Temperature,
        [property: JsonPropertyName("relative_humidity_2m")] double Humidity,
        [property: JsonPropertyName("weather_code")] int WeatherCode,
        [property: JsonPropertyName("wind_speed_10m")] double WindSpeed);

    private record DailyBlock(
        [property: JsonPropertyName("time")] List<string> Time,
        [property: JsonPropertyName("temperature_2m_max")] List<double> TempMax,
        [property: JsonPropertyName("temperature_2m_min")] List<double> TempMin);
}

/// <summary>Maps WMO weather interpretation codes to a short PT-BR description.</summary>
internal static class WeatherCodes
{
    public static string Describe(int code) => code switch
    {
        0 => "Céu limpo",
        1 or 2 => "Parcialmente nublado",
        3 => "Nublado",
        45 or 48 => "Neblina",
        51 or 53 or 55 => "Garoa",
        56 or 57 => "Garoa congelante",
        61 or 63 or 65 => "Chuva",
        66 or 67 => "Chuva congelante",
        71 or 73 or 75 => "Neve",
        77 => "Grãos de neve",
        80 or 81 or 82 => "Pancadas de chuva",
        85 or 86 => "Pancadas de neve",
        95 => "Tempestade",
        96 or 99 => "Tempestade com granizo",
        _ => "Desconhecido"
    };
}
