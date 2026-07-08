using AssistantAPI.Application.DTOs;
using AssistantAPI.Application.Services;
using AssistantAPI.Infrastructure.Cache;
using AssistantAPI.Infrastructure.ExternalApis.OpenMeteo;
using AssistantAPI.Infrastructure.ExternalApis.OpenWeatherMap;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AssistantAPI.Tests;

public class WeatherAggregatorServiceTests
{
    private readonly Mock<ICacheService> _cacheMock = new();
    private readonly Mock<IOpenMeteoClient> _openMeteoMock = new();
    private readonly Mock<IOpenWeatherMapClient> _owmMock = new();
    private readonly WeatherAggregatorService _sut;

    public WeatherAggregatorServiceTests()
    {
        _sut = new WeatherAggregatorService(
            _cacheMock.Object,
            _openMeteoMock.Object,
            _owmMock.Object,
            NullLogger<WeatherAggregatorService>.Instance);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_ShouldReturnCached_WhenCacheHit()
    {
        var cached = new CurrentWeatherResponse("Londrina", 25, "Céu limpo", 60, 10, DateTime.UtcNow);
        _cacheMock.Setup(c => c.GetAsync<CurrentWeatherResponse>("weather:current:londrina"))
            .ReturnsAsync(cached);

        var result = await _sut.GetCurrentWeatherAsync();

        result.Should().BeSameAs(cached);
        _openMeteoMock.Verify(m => m.GetCurrentAsync(), Times.Never);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_ShouldCallOpenMeteo_WhenCacheMiss()
    {
        _cacheMock.Setup(c => c.GetAsync<CurrentWeatherResponse>("weather:current:londrina"))
            .ReturnsAsync((CurrentWeatherResponse?)null);
        var fresh = new CurrentWeatherResponse("Londrina", 28, "Nublado", 55, 12, DateTime.UtcNow);
        _openMeteoMock.Setup(m => m.GetCurrentAsync()).ReturnsAsync(fresh);

        var result = await _sut.GetCurrentWeatherAsync();

        _openMeteoMock.Verify(m => m.GetCurrentAsync(), Times.Once);
        _cacheMock.Verify(c => c.SetAsync("weather:current:londrina", fresh, It.IsAny<TimeSpan>()), Times.Once);
        result.TemperatureC.Should().Be(28);
    }

    [Fact]
    public async Task RefreshCurrentAsync_ShouldFallBackToOpenWeatherMap_WhenOpenMeteoFails()
    {
        _openMeteoMock.Setup(m => m.GetCurrentAsync()).ThrowsAsync(new HttpRequestException("down"));
        var fallback = new CurrentWeatherResponse("Londrina", 22, "chuva", 80, 8, DateTime.UtcNow);
        _owmMock.Setup(m => m.GetCurrentAsync()).ReturnsAsync(fallback);

        var result = await _sut.RefreshCurrentAsync();

        result.Should().BeSameAs(fallback);
        _owmMock.Verify(m => m.GetCurrentAsync(), Times.Once);
    }
}
