using AssistantAPI.Application.Services;

namespace AssistantAPI.Api.Endpoints;

public static class MarketEndpoints
{
    public static void MapMarketEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/market").WithTags("Market");

        group.MapGet("/summary", async (IMarketAggregatorService svc) =>
            Results.Ok(await svc.GetSummaryAsync()));

        group.MapGet("/crypto", async (IMarketAggregatorService svc) =>
        {
            var summary = await svc.GetSummaryAsync();
            return Results.Ok(summary.Crypto);
        });

        group.MapGet("/fx", async (IMarketAggregatorService svc) =>
        {
            var summary = await svc.GetSummaryAsync();
            return Results.Ok(summary.Fx);
        });

        group.MapGet("/metals", async (IMarketAggregatorService svc) =>
        {
            var summary = await svc.GetSummaryAsync();
            return Results.Ok(summary.Metals);
        });
    }
}
