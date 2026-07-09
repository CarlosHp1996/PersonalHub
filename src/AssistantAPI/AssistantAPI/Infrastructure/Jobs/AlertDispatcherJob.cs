using AssistantAPI.Domain.Interfaces;
using AssistantAPI.Infrastructure.Messaging.Publishers;

namespace AssistantAPI.Infrastructure.Jobs;

/// <summary>
/// Runs every 30 seconds (Hangfire). Finds scheduled alerts whose trigger time
/// has passed, publishes them to RabbitMQ, and marks them as sent.
/// </summary>
public class AlertDispatcherJob
{
    private readonly IAlertRepository _repository;
    private readonly IAlertPublisher _publisher;
    private readonly ILogger<AlertDispatcherJob> _logger;

    public AlertDispatcherJob(
        IAlertRepository repository,
        IAlertPublisher publisher,
        ILogger<AlertDispatcherJob> logger)
    {
        _repository = repository;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        var dueAlerts = await _repository.GetDueAsync(DateTime.UtcNow);

        foreach (var alert in dueAlerts)
        {
            try
            {
                await _publisher.PublishAsync(alert);
                alert.MarkAsSent();
                await _repository.UpdateAsync(alert);
                _logger.LogInformation("Alert {AlertId} dispatched", alert.Id);
            }
            catch (Exception ex)
            {
                // Leave the alert as Scheduled so it is retried on the next run.
                _logger.LogError(ex, "Failed to dispatch alert {AlertId}", alert.Id);
            }
        }
    }
}
