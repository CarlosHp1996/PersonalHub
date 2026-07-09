using AssistantAPI.Application.DTOs;

namespace AssistantAPI.Application.Services;

public interface IPolymarketService
{
    Task<PolymarketPortfolioResponse> GetPortfolioAsync();
    Task<IEnumerable<PolymarketPositionResponse>> GetOpenPositionsAsync();
    Task<IEnumerable<PolymarketPositionResponse>> GetClosedPositionsAsync();
    Task<IEnumerable<PolymarketTradeResponse>> GetTradesAsync();
    Task<IEnumerable<PolymarketOrderResponse>> GetOpenOrdersAsync();
}
