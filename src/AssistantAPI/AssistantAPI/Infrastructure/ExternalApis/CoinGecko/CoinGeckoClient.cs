using AssistantAPI.Application.DTOs;

namespace AssistantAPI.Infrastructure.ExternalApis.CoinGecko;

public interface ICoinGeckoClient
{
    /// <summary>
    /// Returns BRL prices with 24h change for the given CoinGecko coin ids
    /// (e.g. "bitcoin", "ethereum", "solana"). Keyed by coin id.
    /// </summary>
    Task<IReadOnlyDictionary<string, PriceQuote>> GetPricesBrlAsync(IEnumerable<string> coinIds);
}

public class CoinGeckoClient : ICoinGeckoClient
{
    private readonly HttpClient _http;

    public CoinGeckoClient(HttpClient http) => _http = http;

    public async Task<IReadOnlyDictionary<string, PriceQuote>> GetPricesBrlAsync(IEnumerable<string> coinIds)
    {
        var ids = string.Join(",", coinIds);
        var url = $"/api/v3/simple/price?ids={ids}&vs_currencies=brl&include_24hr_change=true";

        // Response shape: { "bitcoin": { "brl": 123.4, "brl_24h_change": 2.5 }, ... }
        var raw = await _http.GetFromJsonAsync<Dictionary<string, Dictionary<string, decimal>>>(url)
            ?? new Dictionary<string, Dictionary<string, decimal>>();

        var result = new Dictionary<string, PriceQuote>();
        foreach (var (coin, fields) in raw)
        {
            var price = fields.GetValueOrDefault("brl");
            var change = fields.GetValueOrDefault("brl_24h_change");
            result[coin] = new PriceQuote(price, change);
        }
        return result;
    }
}
