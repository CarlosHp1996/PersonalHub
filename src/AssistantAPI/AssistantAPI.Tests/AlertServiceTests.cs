using AssistantAPI.Application.DTOs;
using AssistantAPI.Application.Services;
using AssistantAPI.Domain.Entities;
using AssistantAPI.Domain.Enums;
using AssistantAPI.Domain.Interfaces;
using FluentAssertions;
using Moq;

namespace AssistantAPI.Tests;

public class AlertServiceTests
{
    private readonly Mock<IAlertRepository> _repoMock = new();
    private readonly AlertService _sut;

    public AlertServiceTests()
    {
        _sut = new AlertService(_repoMock.Object);
    }

    [Fact]
    public async Task CreateAsync_ShouldPersistAlert_WithScheduledStatus()
    {
        Alert? captured = null;
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<Alert>()))
            .Callback<Alert>(a => captured = a)
            .ReturnsAsync((Alert a) => a);

        var request = new CreateAlertRequest("Team meeting", DateTime.UtcNow.AddHours(2));
        var result = await _sut.CreateAsync(request);

        captured.Should().NotBeNull();
        captured!.Status.Should().Be(AlertStatus.Scheduled);
        result.Message.Should().Be("Team meeting");
        result.Status.Should().Be("Scheduled");
    }

    [Fact]
    public async Task GetUpcomingAsync_ShouldReturnOnlyScheduledAlerts()
    {
        // The repository is responsible for filtering; the service maps them through.
        var scheduled = new List<Alert>
        {
            new() { Message = "A", TriggerAt = DateTime.UtcNow.AddHours(1), Status = AlertStatus.Scheduled },
            new() { Message = "B", TriggerAt = DateTime.UtcNow.AddHours(3), Status = AlertStatus.Scheduled }
        };
        _repoMock.Setup(r => r.GetUpcomingAsync()).ReturnsAsync(scheduled);

        var result = await _sut.GetUpcomingAsync();

        result.Should().HaveCount(2);
        result.Should().OnlyContain(a => a.Status == "Scheduled");
    }

    [Fact]
    public async Task CancelAsync_ShouldReturnFalse_WhenNotFound()
    {
        _repoMock.Setup(r => r.CancelAsync(It.IsAny<Guid>())).ReturnsAsync(false);

        var result = await _sut.CancelAsync(Guid.NewGuid());

        result.Should().BeFalse();
    }
}
