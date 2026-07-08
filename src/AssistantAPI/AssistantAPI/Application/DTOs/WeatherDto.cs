namespace AssistantAPI.Application.DTOs;

public record CurrentWeatherResponse(
    string City,
    double TemperatureC,
    string Condition,
    int Humidity,
    double WindSpeedKmh,
    DateTime UpdatedAt);

public record ForecastDay(DateOnly Date, double TempMaxC, double TempMinC);

public record WeatherForecastResponse(string City, IReadOnlyList<ForecastDay> Days);
