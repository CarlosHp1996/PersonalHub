using AssistantAPI.Application.Services;
using AssistantAPI.Domain.Entities;
using AssistantAPI.Infrastructure.Data;

namespace AssistantAPI.Infrastructure.Jobs;

/// <summary>
/// Runs every minute (Hangfire) to proactively refresh the market cache and
/// append a lightweight snapshot to Postgres for historical logging.
/// </summary>
public class MarketRefreshJob
{
    private readonly IMarketAggregatorService _market;
    private readonly AppDbContext _db;
    private readonly ILogger<MarketRefreshJob> _logger;

    public MarketRefreshJob(IMarketAggregatorService market, AppDbContext db, ILogger<MarketRefreshJob> logger)
    {
        _market = market;
        _db = db;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        try
        {
            var summary = await _market.RefreshSummaryAsync();
            await PersistSnapshotAsync(summary);
            _logger.LogInformation("Market cache refreshed at {Time}", summary.LastUpdated);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MarketRefreshJob failed");
        }
    }

    private async Task PersistSnapshotAsync(Application.DTOs.MarketSummaryResponse summary)
    {
        var snapshots = new List<MarketSnapshot>();

        if (summary.Crypto.Btc is not null)
            snapshots.Add(new MarketSnapshot { Symbol = "BTC", Price = summary.Crypto.Btc.Price, Currency = "BRL", Source = "aggregator" });
        if (summary.Crypto.Eth is not null)
            snapshots.Add(new MarketSnapshot { Symbol = "ETH", Price = summary.Crypto.Eth.Price, Currency = "BRL", Source = "aggregator" });
        if (summary.Fx.UsdBrl is not null)
            snapshots.Add(new MarketSnapshot { Symbol = "USD", Price = summary.Fx.UsdBrl.Price, Currency = "BRL", Source = "aggregator" });
        if (summary.Metals.GoldBrlOz is not null)
            snapshots.Add(new MarketSnapshot { Symbol = "GOLD", Price = summary.Metals.GoldBrlOz.Price, Currency = "BRL", Source = "aggregator" });

        if (snapshots.Count == 0)
            return;

        _db.MarketSnapshots.AddRange(snapshots);
        await _db.SaveChangesAsync();
    }
}
