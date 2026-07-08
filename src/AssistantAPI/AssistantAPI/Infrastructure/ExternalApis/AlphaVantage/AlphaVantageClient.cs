using System.Globalization;
using System.Text.Json.Serialization;
using AssistantAPI.Application.DTOs;
using Microsoft.Extensions.Options;
using AssistantAPI.Infrastructure.ExternalApis;

namespace AssistantAPI.Infrastructure.ExternalApis.AlphaVantage;

public interface IAlphaVantageClient
{
    /// <summary>Gold (XAU) price in BRL per ounce. Returns null when no API key is configured or on error.</summary>
    Task<PriceQuote?> GetGoldBrlAsync();
}

public class AlphaVantageClient : IAlphaVantageClient
{
    private readonly HttpClient _http;
    private readonly ExternalApisOptions _options;

    public AlphaVantageClient(HttpClient http, IOptions<ExternalApisOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public async Task<PriceQuote?> GetGoldBrlAsync()
    {
        if (string.IsNullOrWhiteSpace(_options.AlphaVantageKey))
            return null;

        var url = $"/query?function=CURRENCY_EXCHANGE_RATE&from_currency=XAU&to_currency=BRL&apikey={_options.AlphaVantageKey}";
        var response = await _http.GetFromJsonAsync<ExchangeRateEnvelope>(url);

        var rate = response?.Rate?.ExchangeRate;
        if (string.IsNullOrWhiteSpace(rate))
            return null;

        var price = decimal.Parse(rate, CultureInfo.InvariantCulture);
        // Alpha Vantage's currency-exchange endpoint does not expose a 24h delta, so it stays at 0.
        return new PriceQuote(price, 0m);
    }

    private record ExchangeRateEnvelope(
        [property: JsonPropertyName("Realtime Currency Exchange Rate")] RealtimeRate? Rate);

    private record RealtimeRate(
        [property: JsonPropertyName("5. Exchange Rate")] string ExchangeRate);
}
