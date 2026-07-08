using System.Globalization;
using System.Text.Json.Serialization;
using AssistantAPI.Application.DTOs;

namespace AssistantAPI.Infrastructure.ExternalApis.Binance;

public interface IBinanceClient
{
    /// <summary>Returns the last price (in the symbol's quote currency, e.g. USDT) and 24h change %.</summary>
    Task<PriceQuote> GetTickerAsync(string symbol);
}

public class BinanceClient : IBinanceClient
{
    private readonly HttpClient _http;

    public BinanceClient(HttpClient http) => _http = http;

    public async Task<PriceQuote> GetTickerAsync(string symbol)
    {
        var ticker = await _http.GetFromJsonAsync<BinanceTicker>($"/api/v3/ticker/24hr?symbol={symbol}")
            ?? throw new InvalidOperationException($"Binance returned no data for {symbol}");

        var price = decimal.Parse(ticker.LastPrice, CultureInfo.InvariantCulture);
        var change = decimal.Parse(ticker.PriceChangePercent, CultureInfo.InvariantCulture);
        return new PriceQuote(price, change);
    }

    private record BinanceTicker(
        [property: JsonPropertyName("lastPrice")] string LastPrice,
        [property: JsonPropertyName("priceChangePercent")] string PriceChangePercent);
}
