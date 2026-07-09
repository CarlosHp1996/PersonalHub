using AssistantAPI.Domain.Entities;

namespace AssistantAPI.Domain.Interfaces;

public interface IPolymarketRepository
{
    Task<IEnumerable<PolymarketPosition>> GetClosedPositionsAsync(int limit = 50);
    Task<IEnumerable<PolymarketTrade>> GetRecentTradesAsync(int limit = 50);
    Task<IEnumerable<PolymarketOrder>> GetOpenOrdersAsync();
}
