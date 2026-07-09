namespace AssistantAPI.Application.DTOs;

/// <summary>Portfolio summary. Cached in Redis as <c>polymarket:portfolio</c> by the Python tracker.</summary>
public record PolymarketPortfolioResponse(
    decimal TotalValueUsd,
    int OpenPositions,
    decimal UnrealizedPnlUsd,
    decimal UnrealizedPnlPct,
    decimal RealizedPnlUsd,
    DateTime? LastTradeAt,
    bool WssConnected,
    DateTime? UpdatedAt);

/// <summary>Cached in Redis as <c>polymarket:positions</c>.</summary>
public record PolymarketPositionResponse(
    string MarketId,
    string MarketQuestion,
    string Outcome,
    decimal Size,
    decimal AvgPrice,
    decimal? CurrentPrice,
    decimal CostBasisUsd,
    decimal CurrentValueUsd,
    decimal UnrealizedPnlUsd,
    decimal UnrealizedPnlPct);

public record PolymarketTradeResponse(
    string TradeId,
    string MarketId,
    string Side,
    decimal Size,
    decimal Price,
    string Outcome,
    string Status,
    DateTime MatchedAt);

public record PolymarketOrderResponse(
    string OrderId,
    string MarketId,
    string Side,
    string Outcome,
    decimal OriginalSize,
    decimal SizeMatched,
    decimal Price,
    string Status);
