using AssistantAPI.Domain.Entities;
using AssistantAPI.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AssistantAPI.Infrastructure.Data.Repositories;

public class PolymarketRepository : IPolymarketRepository
{
    private readonly AppDbContext _dbContext;

    public PolymarketRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IEnumerable<PolymarketPosition>> GetClosedPositionsAsync(int limit = 50)
    {
        return await _dbContext.PolymarketPositions
            .AsNoTracking()
            .Where(p => p.Status == "closed")
            .OrderByDescending(p => p.SnapshottedAt)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<IEnumerable<PolymarketTrade>> GetRecentTradesAsync(int limit = 50)
    {
        return await _dbContext.PolymarketTrades
            .AsNoTracking()
            .OrderByDescending(t => t.MatchedAt)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<IEnumerable<PolymarketOrder>> GetOpenOrdersAsync()
    {
        return await _dbContext.PolymarketOrders
            .AsNoTracking()
            .Where(o => o.Status == "LIVE")
            .OrderByDescending(o => o.UpdatedAt)
            .ToListAsync();
    }
}
