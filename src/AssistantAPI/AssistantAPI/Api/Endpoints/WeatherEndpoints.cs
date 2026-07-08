using AssistantAPI.Application.Services;

namespace AssistantAPI.Api.Endpoints;

public static class WeatherEndpoints
{
    public static void MapWeatherEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/weather").WithTags("Weather");

        group.MapGet("/current", async (IWeatherAggregatorService svc) =>
            Results.Ok(await svc.GetCurrentWeatherAsync()));

        group.MapGet("/forecast", async (IWeatherAggregatorService svc) =>
            Results.Ok(await svc.GetForecastAsync()));
    }
}
