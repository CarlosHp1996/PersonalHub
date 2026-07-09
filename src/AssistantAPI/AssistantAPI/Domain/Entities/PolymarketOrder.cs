namespace AssistantAPI.Domain.Entities;

/// <summary>Maps to <c>polymarket_orders</c> (written from WebSocket order events by the Python tracker).</summary>
public class PolymarketOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string OrderId { get; set; } = string.Empty;
    public string MarketId { get; set; } = string.Empty;
    public string AssetId { get; set; } = string.Empty;
    public string Side { get; set; } = string.Empty;       // BUY | SELL
    public string Outcome { get; set; } = string.Empty;    // YES | NO
    public decimal OriginalSize { get; set; }
    public decimal SizeMatched { get; set; }
    public decimal Price { get; set; }
    public string? OrderType { get; set; }                 // GTC | GTD | FOK
    public string Status { get; set; } = string.Empty;     // LIVE | MATCHED | CANCELLED | EXPIRED
    public DateTime? Expiration { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
