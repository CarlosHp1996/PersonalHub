using AssistantAPI.Domain.Entities;
using AssistantAPI.Infrastructure.Messaging.Messages;
using MassTransit;

namespace AssistantAPI.Infrastructure.Messaging.Publishers;

public interface IAlertPublisher
{
    Task PublishAsync(Alert alert);
}

public class AlertPublisher : IAlertPublisher
{
    private readonly IPublishEndpoint _bus;

    public AlertPublisher(IPublishEndpoint bus)
    {
        _bus = bus;
    }

    public async Task PublishAsync(Alert alert)
    {
        await _bus.Publish(new AlertTriggeredMessage(alert.Id, alert.Message, DateTime.UtcNow));
    }
}
