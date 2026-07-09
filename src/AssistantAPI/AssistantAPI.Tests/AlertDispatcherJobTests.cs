using AssistantAPI.Domain.Entities;
using AssistantAPI.Domain.Enums;
using AssistantAPI.Domain.Interfaces;
using AssistantAPI.Infrastructure.Jobs;
using AssistantAPI.Infrastructure.Messaging.Publishers;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AssistantAPI.Tests;

public class AlertDispatcherJobTests
{
    private readonly Mock<IAlertRepository> _repoMock = new();
    private readonly Mock<IAlertPublisher> _publisherMock = new();
    private readonly AlertDispatcherJob _sut;

    public AlertDispatcherJobTests()
    {
        _sut = new AlertDispatcherJob(_repoMock.Object, _publisherMock.Object, NullLogger<AlertDispatcherJob>.Instance);
    }

    [Fact]
    public async Task Execute_ShouldPublishToRabbitMQ_ForDueAlerts()
    {
        var alert = new Alert { Message = "Due", TriggerAt = DateTime.UtcNow.AddMinutes(-1) };
        _repoMock.Setup(r => r.GetDueAsync(It.IsAny<DateTime>())).ReturnsAsync(new[] { alert });

        await _sut.ExecuteAsync();

        _publisherMock.Verify(p => p.PublishAsync(alert), Times.Once);
    }

    [Fact]
    public async Task Execute_ShouldMarkAlertAsSent_AfterPublishing()
    {
        var alert = new Alert { Message = "Due", TriggerAt = DateTime.UtcNow.AddMinutes(-1) };
        _repoMock.Setup(r => r.GetDueAsync(It.IsAny<DateTime>())).ReturnsAsync(new[] { alert });

        await _sut.ExecuteAsync();

        _repoMock.Verify(r => r.UpdateAsync(It.Is<Alert>(a => a.Status == AlertStatus.Sent && a.SentAt != null)), Times.Once);
    }

    [Fact]
    public async Task Execute_ShouldNotPublish_WhenNoAlertsAreDue()
    {
        _repoMock.Setup(r => r.GetDueAsync(It.IsAny<DateTime>())).ReturnsAsync(Array.Empty<Alert>());

        await _sut.ExecuteAsync();

        _publisherMock.Verify(p => p.PublishAsync(It.IsAny<Alert>()), Times.Never);
    }
}
