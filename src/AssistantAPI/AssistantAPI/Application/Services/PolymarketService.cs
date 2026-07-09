using AssistantAPI.Application.DTOs;
using AssistantAPI.Domain.Entities;
using AssistantAPI.Domain.Interfaces;
using AssistantAPI.Infrastructure.Cache;

namespace AssistantAPI.Application.Services;

/// <summary>
/// Reads Polymarket data written by the Python tracker: the live portfolio and open
/// positions from Redis, and history (closed positions, trades, orders) from Postgres.
/// Degrades gracefully to empty/zeroed results when the tracker has produced no data
/// (e.g. no Polymarket credentials configured).
/// </summary>
public class PolymarketService : IPolymarketService
{
    private const string PortfolioKey = "polymarket:portfolio";
    private const string PositionsKey = "polymarket:positions";

    private readonly ICacheService _cache;
    private readonly IPolymarketRepository _repository;

    public PolymarketService(ICacheService cache, IPolymarketRepository repository)
    {
        _cache = cache;
        _repository = repository;
    }

    public async Task<PolymarketPortfolioResponse> GetPortfolioAsync()
    {
        var cached = await _cache.GetAsync<PolymarketPortfolioResponse>(PortfolioKey);
        return cached ?? EmptyPortfolio();
    }

    public async Task<IEnumerable<PolymarketPositionResponse>> GetOpenPositionsAsync()
    {
        var cached = await _cache.GetAsync<List<PolymarketPositionResponse>>(PositionsKey);
        return cached ?? Enumerable.Empty<PolymarketPositionResponse>();
    }

    public async Task<IEnumerable<PolymarketPositionResponse>> GetClosedPositionsAsync()
    {
        var positions = await _repository.GetClosedPositionsAsync();
        return positions.Select(MapPosition).ToList();
    }

    public async Task<IEnumerable<PolymarketTradeResponse>> GetTradesAsync()
    {
        var trades = await _repository.GetRecentTradesAsync();
        return trades.Select(t => new PolymarketTradeResponse(
            t.TradeId, t.MarketId, t.Side, t.Size, t.Price, t.Outcome, t.Status, t.MatchedAt)).ToList();
    }

    public async Task<IEnumerable<PolymarketOrderResponse>> GetOpenOrdersAsync()
    {
        var orders = await _repository.GetOpenOrdersAsync();
        return orders.Select(o => new PolymarketOrderResponse(
            o.OrderId, o.MarketId, o.Side, o.Outcome, o.OriginalSize, o.SizeMatched, o.Price, o.Status)).ToList();
    }

    private static PolymarketPortfolioResponse EmptyPortfolio() =>
        new(0m, 0, 0m, 0m, 0m, null, false, null);

    private static PolymarketPositionResponse MapPosition(PolymarketPosition p)
    {
        var costBasis = p.Size * p.AvgPrice;
        var currentValue = p.Size * (p.CurrentPrice ?? p.AvgPrice);
        var pnl = currentValue - costBasis;
        var pnlPct = costBasis != 0 ? Math.Round(pnl / costBasis * 100, 2) : 0m;

        return new PolymarketPositionResponse(
            MarketId: p.MarketId,
            MarketQuestion: p.MarketQuestion,
            Outcome: p.Outcome,
            Size: p.Size,
            AvgPrice: p.AvgPrice,
            CurrentPrice: p.CurrentPrice,
            CostBasisUsd: Math.Round(costBasis, 2),
            CurrentValueUsd: Math.Round(currentValue, 2),
            UnrealizedPnlUsd: Math.Round(pnl, 2),
            UnrealizedPnlPct: pnlPct);
    }
}
