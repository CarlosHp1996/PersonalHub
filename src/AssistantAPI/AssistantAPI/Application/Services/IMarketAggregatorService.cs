using AssistantAPI.Application.DTOs;

namespace AssistantAPI.Application.Services;

public interface IMarketAggregatorService
{
    /// <summary>Returns the market summary, served from cache when available.</summary>
    Task<MarketSummaryResponse> GetSummaryAsync();

    /// <summary>Fetches fresh data from the external APIs and overwrites the cache. Used by the refresh job.</summary>
    Task<MarketSummaryResponse> RefreshSummaryAsync();
}
