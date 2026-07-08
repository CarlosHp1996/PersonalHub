using AssistantAPI.Application.DTOs;
using AssistantAPI.Application.Services;
using AssistantAPI.Infrastructure.Cache;
using AssistantAPI.Infrastructure.ExternalApis.AlphaVantage;
using AssistantAPI.Infrastructure.ExternalApis.AwesomeApi;
using AssistantAPI.Infrastructure.ExternalApis.Binance;
using AssistantAPI.Infrastructure.ExternalApis.CoinGecko;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AssistantAPI.Tests;

public class MarketAggregatorServiceTests
{
    private readonly Mock<ICacheService> _cacheMock = new();
    private readonly Mock<IBinanceClient> _binanceMock = new();
    private readonly Mock<IAwesomeApiClient> _awesomeMock = new();
    private readonly Mock<ICoinGeckoClient> _coinGeckoMock = new();
    private readonly Mock<IAlphaVantageClient> _alphaMock = new();
    private readonly MarketAggregatorService _sut;

    public MarketAggregatorServiceTests()
    {
        _sut = new MarketAggregatorService(
            _cacheMock.Object,
            _binanceMock.Object,
            _awesomeMock.Object,
            _coinGeckoMock.Object,
            _alphaMock.Object,
            NullLogger<MarketAggregatorService>.Instance);
    }

    [Fact]
    public async Task GetSummaryAsync_ShouldReturnCached_WhenCacheHit()
    {
        var cached = new MarketSummaryResponse(
            new CryptoBlock(new PriceQuote(500000, 1), null, null),
            new FxBlock(new PriceQuote(5.7m, -0.2m), null),
            new MetalsBlock(null),
            DateTime.UtcNow);
        _cacheMock.Setup(c => c.GetAsync<MarketSummaryResponse>("market:summary")).ReturnsAsync(cached);

        var result = await _sut.GetSummaryAsync();

        result.Should().BeSameAs(cached);
        _awesomeMock.Verify(a => a.GetQuotesAsync(It.IsAny<IEnumerable<string>>()), Times.Never);
        _binanceMock.Verify(b => b.GetTickerAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GetSummaryAsync_ShouldCallApis_WhenCacheMiss()
    {
        _cacheMock.Setup(c => c.GetAsync<MarketSummaryResponse>("market:summary"))
            .ReturnsAsync((MarketSummaryResponse?)null);
        SetupHappyPathClients();

        var result = await _sut.GetSummaryAsync();

        _awesomeMock.Verify(a => a.GetQuotesAsync(It.IsAny<IEnumerable<string>>()), Times.Once);
        _binanceMock.Verify(b => b.GetTickerAsync("BTCUSDT"), Times.Once);
        result.Fx.UsdBrl!.Price.Should().Be(5.70m);
        result.Crypto.Btc!.Price.Should().Be(570000m); // 100000 USD * 5.70
    }

    [Fact]
    public async Task GetSummaryAsync_ShouldStoreInCache_AfterApiCall()
    {
        _cacheMock.Setup(c => c.GetAsync<MarketSummaryResponse>("market:summary"))
            .ReturnsAsync((MarketSummaryResponse?)null);
        SetupHappyPathClients();

        await _sut.GetSummaryAsync();

        _cacheMock.Verify(c => c.SetAsync(
            "market:summary",
            It.IsAny<MarketSummaryResponse>(),
            It.IsAny<TimeSpan>()), Times.Once);
    }

    [Fact]
    public async Task RefreshSummaryAsync_ShouldFallBackToCoinGecko_WhenBinanceFails()
    {
        _awesomeMock.Setup(a => a.GetQuotesAsync(It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(new Dictionary<string, PriceQuote> { ["USDBRL"] = new(5.70m, -0.2m) });
        _binanceMock.Setup(b => b.GetTickerAsync(It.IsAny<string>()))
            .ThrowsAsync(new HttpRequestException("boom"));
        _coinGeckoMock.Setup(c => c.GetPricesBrlAsync(It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(new Dictionary<string, PriceQuote> { ["bitcoin"] = new(480000m, 3m) });
        _alphaMock.Setup(a => a.GetGoldBrlAsync()).ReturnsAsync((PriceQuote?)null);

        var result = await _sut.RefreshSummaryAsync();

        _coinGeckoMock.Verify(c => c.GetPricesBrlAsync(It.IsAny<IEnumerable<string>>()), Times.Once);
        result.Crypto.Btc!.Price.Should().Be(480000m);
    }

    private void SetupHappyPathClients()
    {
        _awesomeMock.Setup(a => a.GetQuotesAsync(It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(new Dictionary<string, PriceQuote>
            {
                ["USDBRL"] = new(5.70m, -0.2m),
                ["EURBRL"] = new(6.20m, 0.1m)
            });
        _binanceMock.Setup(b => b.GetTickerAsync("BTCUSDT")).ReturnsAsync(new PriceQuote(100000m, 2.4m));
        _binanceMock.Setup(b => b.GetTickerAsync("ETHUSDT")).ReturnsAsync(new PriceQuote(3000m, -0.8m));
        _binanceMock.Setup(b => b.GetTickerAsync("SOLUSDT")).ReturnsAsync(new PriceQuote(150m, 5m));
        _alphaMock.Setup(a => a.GetGoldBrlAsync()).ReturnsAsync(new PriceQuote(18000m, 0.8m));
    }
}
