namespace AssistantAPI.Domain.Entities;

/// <summary>Maps to <c>polymarket_trades</c> (written from WebSocket trade events by the Python tracker).</summary>
public class PolymarketTrade
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TradeId { get; set; } = string.Empty;
    public string MarketId { get; set; } = string.Empty;
    public string AssetId { get; set; } = string.Empty;
    public string Side { get; set; } = string.Empty;       // BUY | SELL
    public decimal Size { get; set; }
    public decimal Price { get; set; }
    public int FeeRateBps { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;     // MATCHED | CONFIRMED | RETRYING
    public string? TraderSide { get; set; }                // TAKER | MAKER
    public string? TransactionHash { get; set; }
    public DateTime MatchedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
