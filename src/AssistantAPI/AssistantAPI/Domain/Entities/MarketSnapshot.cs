namespace AssistantAPI.Domain.Entities;

/// <summary>
/// Optional history log of market prices. Written periodically by the
/// <c>MarketRefreshJob</c> so we keep a lightweight time series in Postgres.
/// </summary>
public class MarketSnapshot
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Symbol { get; set; } = string.Empty;   // BTC, ETH, USD, GOLD...
    public decimal Price { get; set; }
    public string Currency { get; set; } = "BRL";
    public string? Source { get; set; }
    public DateTime CapturedAt { get; private set; } = DateTime.UtcNow;
}
