using System.Globalization;
using System.Text.Json.Serialization;
using AssistantAPI.Application.DTOs;

namespace AssistantAPI.Infrastructure.ExternalApis.AwesomeApi;

public interface IAwesomeApiClient
{
    /// <summary>
    /// Fetches BRL quotes for the given pairs (e.g. "USD-BRL", "EUR-BRL").
    /// Keys in the returned dictionary are normalized without the dash (e.g. "USDBRL").
    /// </summary>
    Task<IReadOnlyDictionary<string, PriceQuote>> GetQuotesAsync(IEnumerable<string> pairs);
}

public class AwesomeApiClient : IAwesomeApiClient
{
    private readonly HttpClient _http;

    public AwesomeApiClient(HttpClient http) => _http = http;

    public async Task<IReadOnlyDictionary<string, PriceQuote>> GetQuotesAsync(IEnumerable<string> pairs)
    {
        var joined = string.Join(",", pairs);
        var raw = await _http.GetFromJsonAsync<Dictionary<string, AwesomeQuote>>($"/json/last/{joined}")
            ?? new Dictionary<string, AwesomeQuote>();

        var result = new Dictionary<string, PriceQuote>();
        foreach (var (key, quote) in raw)
        {
            var price = decimal.Parse(quote.Bid, CultureInfo.InvariantCulture);
            var change = decimal.Parse(quote.PctChange, CultureInfo.InvariantCulture);
            result[key] = new PriceQuote(price, change);
        }
        return result;
    }

    private record AwesomeQuote(
        [property: JsonPropertyName("bid")] string Bid,
        [property: JsonPropertyName("pctChange")] string PctChange);
}
