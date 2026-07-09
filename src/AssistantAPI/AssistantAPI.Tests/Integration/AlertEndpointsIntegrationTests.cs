using System.Net;
using System.Net.Http.Json;
using AssistantAPI.Application.DTOs;
using FluentAssertions;

namespace AssistantAPI.Tests.Integration;

public class AlertEndpointsIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AlertEndpointsIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task POST_Alerts_ShouldReturn201_WithValidPayload()
    {
        var payload = new { message = "Team meeting", triggerAt = DateTime.UtcNow.AddHours(2) };

        var response = await _client.PostAsJsonAsync("/api/alerts", payload);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<AlertResponse>();
        body!.Status.Should().Be("Scheduled");
    }

    [Fact]
    public async Task POST_Alerts_ShouldReturn400_WhenMessageEmpty()
    {
        var payload = new { message = "", triggerAt = DateTime.UtcNow.AddHours(2) };

        var response = await _client.PostAsJsonAsync("/api/alerts", payload);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GET_Alerts_ShouldReturnUpcomingAlerts()
    {
        await _client.PostAsJsonAsync("/api/alerts",
            new { message = "Dentist", triggerAt = DateTime.UtcNow.AddDays(1) });

        var response = await _client.GetAsync("/api/alerts");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var alerts = await response.Content.ReadFromJsonAsync<List<AlertResponse>>();
        alerts!.Should().Contain(a => a.Message == "Dentist");
    }

    [Fact]
    public async Task DELETE_Alerts_ShouldReturn204_WhenAlertExists()
    {
        var created = await (await _client.PostAsJsonAsync("/api/alerts",
            new { message = "Cancelable", triggerAt = DateTime.UtcNow.AddHours(3) }))
            .Content.ReadFromJsonAsync<AlertResponse>();

        var response = await _client.DeleteAsync($"/api/alerts/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task DELETE_Alerts_ShouldReturn404_WhenNotFound()
    {
        var response = await _client.DeleteAsync($"/api/alerts/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
