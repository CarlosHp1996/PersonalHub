using AssistantAPI.Application.DTOs;

namespace AssistantAPI.Application.Services;

public interface IAlertService
{
    Task<IEnumerable<AlertResponse>> GetUpcomingAsync();
    Task<AlertResponse> CreateAsync(CreateAlertRequest request);
    Task<bool> CancelAsync(Guid id);
}
