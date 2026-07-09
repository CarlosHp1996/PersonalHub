using AssistantAPI.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssistantAPI.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<MarketSnapshot> MarketSnapshots => Set<MarketSnapshot>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<PolymarketPosition> PolymarketPositions => Set<PolymarketPosition>();
    public DbSet<PolymarketTrade> PolymarketTrades => Set<PolymarketTrade>();
    public DbSet<PolymarketOrder> PolymarketOrders => Set<PolymarketOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Bill>(e =>
        {
            e.HasKey(b => b.Id);
            e.Property(b => b.Name).HasMaxLength(255).IsRequired();
            e.Property(b => b.Amount).HasPrecision(10, 2);
            e.Property(b => b.Status).HasConversion<string>();
        });

        modelBuilder.Entity<MarketSnapshot>(e =>
        {
            e.HasKey(m => m.Id);
            e.Property(m => m.Symbol).HasMaxLength(20).IsRequired();
            e.Property(m => m.Price).HasPrecision(20, 8);
            e.Property(m => m.Currency).HasMaxLength(5).IsRequired();
            e.Property(m => m.Source).HasMaxLength(50);
            e.HasIndex(m => new { m.Symbol, m.CapturedAt });
        });

        modelBuilder.Entity<Alert>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.Message).HasMaxLength(1000).IsRequired();
            e.Property(a => a.Status).HasConversion<string>();
            e.HasIndex(a => new { a.Status, a.TriggerAt });
        });

        // Polymarket tables are written directly by the Python tracker (raw SQL,
        // snake_case) and only read here — column names are mapped explicitly to
        // match ARCHITECTURE.md §6 rather than relying on EF's PascalCase default.
        modelBuilder.Entity<PolymarketPosition>(e =>
        {
            e.ToTable("polymarket_positions");
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).HasColumnName("id");
            e.Property(p => p.MarketId).HasColumnName("market_id").HasMaxLength(255).IsRequired();
            e.Property(p => p.MarketQuestion).HasColumnName("market_question").IsRequired();
            e.Property(p => p.AssetId).HasColumnName("asset_id").HasMaxLength(255).IsRequired();
            e.Property(p => p.Outcome).HasColumnName("outcome").HasMaxLength(10).IsRequired();
            e.Property(p => p.Size).HasColumnName("size").HasPrecision(20, 6);
            e.Property(p => p.AvgPrice).HasColumnName("avg_price").HasPrecision(10, 6);
            e.Property(p => p.CurrentPrice).HasColumnName("current_price").HasPrecision(10, 6);
            e.Property(p => p.UnrealizedPnl).HasColumnName("unrealized_pnl").HasPrecision(20, 6);
            e.Property(p => p.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
            e.Property(p => p.SnapshottedAt).HasColumnName("snapshotted_at");
            e.HasIndex(p => new { p.Status, p.SnapshottedAt });
        });

        modelBuilder.Entity<PolymarketTrade>(e =>
        {
            e.ToTable("polymarket_trades");
            e.HasKey(t => t.Id);
            e.Property(t => t.Id).HasColumnName("id");
            e.Property(t => t.TradeId).HasColumnName("trade_id").HasMaxLength(255).IsRequired();
            e.Property(t => t.MarketId).HasColumnName("market_id").HasMaxLength(255).IsRequired();
            e.Property(t => t.AssetId).HasColumnName("asset_id").HasMaxLength(255).IsRequired();
            e.Property(t => t.Side).HasColumnName("side").HasMaxLength(10).IsRequired();
            e.Property(t => t.Size).HasColumnName("size").HasPrecision(20, 6);
            e.Property(t => t.Price).HasColumnName("price").HasPrecision(10, 6);
            e.Property(t => t.FeeRateBps).HasColumnName("fee_rate_bps");
            e.Property(t => t.Outcome).HasColumnName("outcome").HasMaxLength(10).IsRequired();
            e.Property(t => t.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
            e.Property(t => t.TraderSide).HasColumnName("trader_side").HasMaxLength(10);
            e.Property(t => t.TransactionHash).HasColumnName("transaction_hash").HasMaxLength(255);
            e.Property(t => t.MatchedAt).HasColumnName("matched_at");
            e.Property(t => t.CreatedAt).HasColumnName("created_at");
            e.HasIndex(t => t.TradeId).IsUnique();
            e.HasIndex(t => t.MatchedAt);
        });

        modelBuilder.Entity<PolymarketOrder>(e =>
        {
            e.ToTable("polymarket_orders");
            e.HasKey(o => o.Id);
            e.Property(o => o.Id).HasColumnName("id");
            e.Property(o => o.OrderId).HasColumnName("order_id").HasMaxLength(255).IsRequired();
            e.Property(o => o.MarketId).HasColumnName("market_id").HasMaxLength(255).IsRequired();
            e.Property(o => o.AssetId).HasColumnName("asset_id").HasMaxLength(255).IsRequired();
            e.Property(o => o.Side).HasColumnName("side").HasMaxLength(10).IsRequired();
            e.Property(o => o.Outcome).HasColumnName("outcome").HasMaxLength(10).IsRequired();
            e.Property(o => o.OriginalSize).HasColumnName("original_size").HasPrecision(20, 6);
            e.Property(o => o.SizeMatched).HasColumnName("size_matched").HasPrecision(20, 6);
            e.Property(o => o.Price).HasColumnName("price").HasPrecision(10, 6);
            e.Property(o => o.OrderType).HasColumnName("order_type").HasMaxLength(10);
            e.Property(o => o.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
            e.Property(o => o.Expiration).HasColumnName("expiration");
            e.Property(o => o.CreatedAt).HasColumnName("created_at");
            e.Property(o => o.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(o => o.OrderId).IsUnique();
            e.HasIndex(o => o.Status);
        });
    }
}
