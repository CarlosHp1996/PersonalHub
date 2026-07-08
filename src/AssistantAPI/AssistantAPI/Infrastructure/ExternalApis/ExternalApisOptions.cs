namespace AssistantAPI.Infrastructure.ExternalApis;

/// <summary>Bound from the "ExternalApis" configuration section.</summary>
public class ExternalApisOptions
{
    public const string SectionName = "ExternalApis";

    public string Binance { get; set; } = "https://api.binance.com";
    public string AwesomeApi { get; set; } = "https://economia.awesomeapi.com.br";
    public string CoinGecko { get; set; } = "https://api.coingecko.com";
    public string AlphaVantage { get; set; } = "https://www.alphavantage.co";
    public string AlphaVantageKey { get; set; } = "";
    public string OpenMeteo { get; set; } = "https://api.open-meteo.com";
    public string OpenWeatherMap { get; set; } = "https://api.openweathermap.org";
    public string OpenWeatherMapKey { get; set; } = "";

    public double WeatherLatitude { get; set; } = -23.31;
    public double WeatherLongitude { get; set; } = -51.17;
    public string WeatherCity { get; set; } = "Londrina";
}
