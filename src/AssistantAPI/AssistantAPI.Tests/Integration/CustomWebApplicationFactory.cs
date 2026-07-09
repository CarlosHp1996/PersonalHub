using AssistantAPI.Application.DTOs;
using AssistantAPI.Application.Services;
using AssistantAPI.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AssistantAPI.Tests.Integration;

/// <summary>
/// Boots the real API in the "Testing" environment (which skips Hangfire,
/// MassTransit and migrations) and swaps Postgres for a unique in-memory
/// database. The market/weather aggregators are replaced with deterministic
/// fakes so integration tests never hit external APIs.
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"itest_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Replace the Npgsql DbContext with an in-memory one.
            var toRemove = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>)
                         || d.ServiceType == typeof(DbContextOptions))
                .ToList();
            foreach (var d in toRemove)
                services.Remove(d);

            services.AddDbContext<AppDbContext>(opt => opt.UseInMemoryDatabase(_dbName));

            // Deterministic aggregators (no external HTTP during integration tests).
            services.RemoveAll<IMarketAggregatorService>();
            services.AddScoped<IMarketAggregatorService, FakeMarketAggregatorService>();
            services.RemoveAll<IWeatherAggregatorService>();
            services.AddScoped<IWeatherAggregatorService, FakeWeatherAggregatorService>();
        });
    }
}

internal class FakeMarketAggregatorService : IMarketAggregatorService
{
    private static readonly MarketSummaryResponse Sample = new(
        new CryptoBlock(new PriceQuote(570000m, 2.4m), new PriceQuote(17100m, -0.8m), null),
        new FxBlock(new PriceQuote(5.70m, -0.3m), new PriceQuote(6.20m, 0.1m)),
        new MetalsBlock(new PriceQuote(18000m, 0.8m)),
        DateTime.UtcNow);

    public Task<MarketSummaryResponse> GetSummaryAsync() => Task.FromResult(Sample);
    public Task<MarketSummaryResponse> RefreshSummaryAsync() => Task.FromResult(Sample);
}

internal class FakeWeatherAggregatorService : IWeatherAggregatorService
{
    private static readonly CurrentWeatherResponse Current =
        new("Londrina", 27, "Céu limpo", 58, 11, DateTime.UtcNow);

    public Task<CurrentWeatherResponse> GetCurrentWeatherAsync() => Task.FromResult(Current);
    public Task<CurrentWeatherResponse> RefreshCurrentAsync() => Task.FromResult(Current);
    public Task<WeatherForecastResponse> GetForecastAsync() =>
        Task.FromResult(new WeatherForecastResponse("Londrina", new List<ForecastDay>
        {
            new(DateOnly.FromDateTime(DateTime.UtcNow), 30, 20)
        }));
}
