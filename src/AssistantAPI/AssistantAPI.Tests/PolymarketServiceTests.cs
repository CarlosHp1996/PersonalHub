using AssistantAPI.Application.DTOs;
using AssistantAPI.Application.Services;
using AssistantAPI.Domain.Entities;
using AssistantAPI.Domain.Interfaces;
using AssistantAPI.Infrastructure.Cache;
using FluentAssertions;
using Moq;

namespace AssistantAPI.Tests;

public class PolymarketServiceTests
{
    private readonly Mock<ICacheService> _cacheMock = new();
    private readonly Mock<IPolymarketRepository> _repoMock = new();
    private readonly PolymarketService _sut;

    public PolymarketServiceTests()
    {
        _sut = new PolymarketService(_cacheMock.Object, _repoMock.Object);
    }

    [Fact]
    public async Task GetPortfolioAsync_ShouldReturnFromCache_WhenCacheHit()
    {
        var cached = new PolymarketPortfolioResponse(1245.50m, 4, 87.30m, 7.54m, 320.00m,
            DateTime.UtcNow, true, DateTime.UtcNow);
        _cacheMock.Setup(c => c.GetAsync<PolymarketPortfolioResponse>("polymarket:portfolio"))
            .ReturnsAsync(cached);

        var result = await _sut.GetPortfolioAsync();

        result.Should().BeSameAs(cached);
    }

    [Fact]
    public async Task GetPortfolioAsync_ShouldReturnEmptyPortfolio_WhenNoTrackerDataYet()
    {
        _cacheMock.Setup(c => c.GetAsync<PolymarketPortfolioResponse>("polymarket:portfolio"))
            .ReturnsAsync((PolymarketPortfolioResponse?)null);

        var result = await _sut.GetPortfolioAsync();

        result.TotalValueUsd.Should().Be(0m);
        result.OpenPositions.Should().Be(0);
        result.WssConnected.Should().BeFalse();
    }

    [Fact]
    public async Task GetOpenPositionsAsync_ShouldReturnEmptyList_WhenNoPositions()
    {
        _cacheMock.Setup(c => c.GetAsync<List<PolymarketPositionResponse>>("polymarket:positions"))
            .ReturnsAsync((List<PolymarketPositionResponse>?)null);

        var result = await _sut.GetOpenPositionsAsync();

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetClosedPositionsAsync_ShouldCalculateUnrealizedPnl_Correctly()
    {
        var positions = new List<PolymarketPosition>
        {
            new()
            {
                MarketId = "0xabc", MarketQuestion = "Will BTC exceed $100k?", Outcome = "YES",
                Size = 50m, AvgPrice = 0.57m, CurrentPrice = 0.72m, Status = "closed"
            }
        };
        _repoMock.Setup(r => r.GetClosedPositionsAsync(It.IsAny<int>())).ReturnsAsync(positions);

        var result = (await _sut.GetClosedPositionsAsync()).ToList();

        result.Should().HaveCount(1);
        result[0].CostBasisUsd.Should().Be(28.50m);
        result[0].CurrentValueUsd.Should().Be(36.00m);
        result[0].UnrealizedPnlUsd.Should().Be(7.50m);
    }
}
