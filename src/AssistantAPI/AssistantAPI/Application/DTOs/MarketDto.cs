namespace AssistantAPI.Application.DTOs;

/// <summary>A single price quote with its 24h percentage change.</summary>
public record PriceQuote(decimal Price, decimal ChangePct24h);

public record CryptoBlock(PriceQuote? Btc, PriceQuote? Eth, PriceQuote? Sol);

public record FxBlock(PriceQuote? UsdBrl, PriceQuote? EurBrl);

public record MetalsBlock(PriceQuote? GoldBrlOz);

/// <summary>Full market summary used by the morning report and the /market command.</summary>
public record MarketSummaryResponse(
    CryptoBlock Crypto,
    FxBlock Fx,
    MetalsBlock Metals,
    DateTime LastUpdated);
