using System.Net;
using System.Net.Http.Json;
using AssistantAPI.Application.DTOs;
using FluentAssertions;

namespace AssistantAPI.Tests.Integration;

public class MarketWeatherPolymarketIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public MarketWeatherPolymarketIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GET_Health_ShouldReturn200()
    {
        var response = await _client.GetAsync("/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GET_MarketSummary_ShouldReturn200_WithData()
    {
        var response = await _client.GetAsync("/api/market/summary");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var summary = await response.Content.ReadFromJsonAsync<MarketSummaryResponse>();
        summary!.Fx.UsdBrl!.Price.Should().Be(5.70m);
    }

    [Fact]
    public async Task GET_WeatherCurrent_ShouldReturn200_WithData()
    {
        var response = await _client.GetAsync("/api/weather/current");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var weather = await response.Content.ReadFromJsonAsync<CurrentWeatherResponse>();
        weather!.City.Should().Be("Londrina");
    }

    [Fact]
    public async Task GET_PolymarketPortfolio_ShouldReturn200_Zeroed_WhenNoData()
    {
        // With no Redis data (fail-soft cache miss) and no tracker, the service
        // degrades gracefully to a zeroed portfolio rather than failing.
        var response = await _client.GetAsync("/api/polymarket/portfolio");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var portfolio = await response.Content.ReadFromJsonAsync<PolymarketPortfolioResponse>();
        portfolio!.OpenPositions.Should().Be(0);
        portfolio.WssConnected.Should().BeFalse();
    }

    [Fact]
    public async Task GET_PolymarketPositions_ShouldReturn200_EmptyList()
    {
        var response = await _client.GetAsync("/api/polymarket/positions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var positions = await response.Content.ReadFromJsonAsync<List<PolymarketPositionResponse>>();
        positions!.Should().BeEmpty();
    }

    [Fact]
    public async Task GET_PolymarketTrades_ShouldReturn200_EmptyList()
    {
        var response = await _client.GetAsync("/api/polymarket/trades");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var trades = await response.Content.ReadFromJsonAsync<List<PolymarketTradeResponse>>();
        trades!.Should().BeEmpty();
    }
}
