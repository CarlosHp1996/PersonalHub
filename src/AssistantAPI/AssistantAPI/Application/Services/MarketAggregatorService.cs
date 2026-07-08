using AssistantAPI.Application.DTOs;
using AssistantAPI.Infrastructure.Cache;
using AssistantAPI.Infrastructure.ExternalApis.AlphaVantage;
using AssistantAPI.Infrastructure.ExternalApis.AwesomeApi;
using AssistantAPI.Infrastructure.ExternalApis.Binance;
using AssistantAPI.Infrastructure.ExternalApis.CoinGecko;

namespace AssistantAPI.Application.Services;

public class MarketAggregatorService : IMarketAggregatorService
{
    private const string CacheKey = "market:summary";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);

    private readonly ICacheService _cache;
    private readonly IBinanceClient _binance;
    private readonly IAwesomeApiClient _awesomeApi;
    private readonly ICoinGeckoClient _coinGecko;
    private readonly IAlphaVantageClient _alphaVantage;
    private readonly ILogger<MarketAggregatorService> _logger;

    public MarketAggregatorService(
        ICacheService cache,
        IBinanceClient binance,
        IAwesomeApiClient awesomeApi,
        ICoinGeckoClient coinGecko,
        IAlphaVantageClient alphaVantage,
        ILogger<MarketAggregatorService> logger)
    {
        _cache = cache;
        _binance = binance;
        _awesomeApi = awesomeApi;
        _coinGecko = coinGecko;
        _alphaVantage = alphaVantage;
        _logger = logger;
    }

    public async Task<MarketSummaryResponse> GetSummaryAsync()
    {
        var cached = await _cache.GetAsync<MarketSummaryResponse>(CacheKey);
        if (cached is not null)
            return cached;

        return await RefreshSummaryAsync();
    }

    public async Task<MarketSummaryResponse> RefreshSummaryAsync()
    {
        // FX first — crypto BRL conversion depends on the USD/BRL rate.
        var fx = await GetFxAsync();
        var cryptoTask = GetCryptoAsync(fx.UsdBrl?.Price);
        var goldTask = GetGoldAsync();
        await Task.WhenAll(cryptoTask, goldTask);

        var summary = new MarketSummaryResponse(
            Crypto: cryptoTask.Result,
            Fx: fx,
            Metals: new MetalsBlock(goldTask.Result),
            LastUpdated: DateTime.UtcNow);

        await _cache.SetAsync(CacheKey, summary, CacheTtl);
        return summary;
    }

    private async Task<FxBlock> GetFxAsync()
    {
        try
        {
            var quotes = await _awesomeApi.GetQuotesAsync(new[] { "USD-BRL", "EUR-BRL" });
            return new FxBlock(
                UsdBrl: quotes.GetValueOrDefault("USDBRL"),
                EurBrl: quotes.GetValueOrDefault("EURBRL"));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch FX rates from AwesomeAPI");
            return new FxBlock(null, null);
        }
    }

    private async Task<CryptoBlock> GetCryptoAsync(decimal? usdBrl)
    {
        // Primary: Binance (USD) converted to BRL via the USD/BRL rate.
        if (usdBrl is > 0)
        {
            try
            {
                var btc = await _binance.GetTickerAsync("BTCUSDT");
                var eth = await _binance.GetTickerAsync("ETHUSDT");
                var sol = await _binance.GetTickerAsync("SOLUSDT");
                return new CryptoBlock(
                    Btc: ToBrl(btc, usdBrl.Value),
                    Eth: ToBrl(eth, usdBrl.Value),
                    Sol: ToBrl(sol, usdBrl.Value));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Binance crypto fetch failed; falling back to CoinGecko");
            }
        }

        // Fallback: CoinGecko native BRL prices.
        try
        {
            var prices = await _coinGecko.GetPricesBrlAsync(new[] { "bitcoin", "ethereum", "solana" });
            return new CryptoBlock(
                Btc: prices.GetValueOrDefault("bitcoin"),
                Eth: prices.GetValueOrDefault("ethereum"),
                Sol: prices.GetValueOrDefault("solana"));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "CoinGecko crypto fetch failed");
            return new CryptoBlock(null, null, null);
        }
    }

    private async Task<PriceQuote?> GetGoldAsync()
    {
        try
        {
            return await _alphaVantage.GetGoldBrlAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch gold price from AlphaVantage");
            return null;
        }
    }

    private static PriceQuote ToBrl(PriceQuote usdQuote, decimal usdBrl) =>
        new(Math.Round(usdQuote.Price * usdBrl, 2), usdQuote.ChangePct24h);
}
