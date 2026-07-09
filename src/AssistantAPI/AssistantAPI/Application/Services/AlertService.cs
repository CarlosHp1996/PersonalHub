using AssistantAPI.Application.DTOs;
using AssistantAPI.Domain.Entities;
using AssistantAPI.Domain.Interfaces;

namespace AssistantAPI.Application.Services;

public class AlertService : IAlertService
{
    private readonly IAlertRepository _repository;

    public AlertService(IAlertRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<AlertResponse>> GetUpcomingAsync()
    {
        var alerts = await _repository.GetUpcomingAsync();
        return alerts.Select(MapToResponse).ToList();
    }

    public async Task<AlertResponse> CreateAsync(CreateAlertRequest request)
    {
        var alert = new Alert
        {
            Message = request.Message,
            // Normalize to UTC so the dispatcher can compare against DateTime.UtcNow.
            TriggerAt = request.TriggerAt.ToUniversalTime()
        };

        var created = await _repository.CreateAsync(alert);
        return MapToResponse(created);
    }

    public Task<bool> CancelAsync(Guid id) => _repository.CancelAsync(id);

    private static AlertResponse MapToResponse(Alert alert) => new(
        Id: alert.Id,
        Message: alert.Message,
        TriggerAt: alert.TriggerAt,
        Status: alert.Status.ToString(),
        SentAt: alert.SentAt,
        CreatedAt: alert.CreatedAt);
}
