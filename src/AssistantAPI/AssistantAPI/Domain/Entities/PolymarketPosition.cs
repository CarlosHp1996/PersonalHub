namespace AssistantAPI.Domain.Entities;

/// <summary>
/// Snapshot of a Polymarket position. Written by the Python tracker, read by the API.
/// Maps to the <c>polymarket_positions</c> table.
/// </summary>
public class PolymarketPosition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string MarketId { get; set; } = string.Empty;
    public string MarketQuestion { get; set; } = string.Empty;
    public string AssetId { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;   // YES | NO
    public decimal Size { get; set; }
    public decimal AvgPrice { get; set; }
    public decimal? CurrentPrice { get; set; }
    public decimal? UnrealizedPnl { get; set; }
    public string Status { get; set; } = "open";           // open | closed
    public DateTime SnapshottedAt { get; set; } = DateTime.UtcNow;
}
