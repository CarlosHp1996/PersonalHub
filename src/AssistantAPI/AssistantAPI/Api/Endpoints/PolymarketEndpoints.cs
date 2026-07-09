using AssistantAPI.Application.Services;

namespace AssistantAPI.Api.Endpoints;

public static class PolymarketEndpoints
{
    public static void MapPolymarketEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/polymarket").WithTags("Polymarket");

        group.MapGet("/portfolio", async (IPolymarketService svc) =>
            Results.Ok(await svc.GetPortfolioAsync()));

        group.MapGet("/positions", async (IPolymarketService svc) =>
            Results.Ok(await svc.GetOpenPositionsAsync()));

        group.MapGet("/positions/closed", async (IPolymarketService svc) =>
            Results.Ok(await svc.GetClosedPositionsAsync()));

        group.MapGet("/trades", async (IPolymarketService svc) =>
            Results.Ok(await svc.GetTradesAsync()));

        group.MapGet("/orders", async (IPolymarketService svc) =>
            Results.Ok(await svc.GetOpenOrdersAsync()));
    }
}
