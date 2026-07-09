using System.Net;
using System.Net.Http.Json;
using AssistantAPI.Application.DTOs;
using FluentAssertions;

namespace AssistantAPI.Tests.Integration;

public class BillEndpointsIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public BillEndpointsIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task POST_Bills_ShouldReturn201_WithValidPayload()
    {
        var payload = new { name = "Internet", amount = 99.90, dueDate = "2026-12-01", notes = "Vivo" };

        var response = await _client.PostAsJsonAsync("/api/bills", payload);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<BillResponse>();
        body!.Name.Should().Be("Internet");
        body.Status.Should().Be("Pending");
    }

    [Fact]
    public async Task POST_Bills_ShouldReturn400_WhenAmountIsNegative()
    {
        var payload = new { name = "Bad", amount = -1.0, dueDate = "2026-12-01" };

        var response = await _client.PostAsJsonAsync("/api/bills", payload);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GET_Bills_ShouldReturnCreatedBill()
    {
        await _client.PostAsJsonAsync("/api/bills",
            new { name = "Energia", amount = 210.0, dueDate = "2026-12-10" });

        var response = await _client.GetAsync("/api/bills");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await response.Content.ReadFromJsonAsync<BillListResponse>();
        list!.Data.Should().Contain(b => b.Name == "Energia");
    }

    [Fact]
    public async Task PATCH_Bills_Pay_ShouldReturn200_AndMarkPaid()
    {
        var created = await (await _client.PostAsJsonAsync("/api/bills",
            new { name = "Agua", amount = 80.0, dueDate = "2026-12-05" }))
            .Content.ReadFromJsonAsync<BillResponse>();

        var response = await _client.PatchAsync($"/api/bills/{created!.Id}/pay", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var paid = await response.Content.ReadFromJsonAsync<BillResponse>();
        paid!.Status.Should().Be("Paid");
    }

    [Fact]
    public async Task GET_Bills_ShouldFilterByStatus_WhenStatusProvided()
    {
        var response = await _client.GetAsync("/api/bills?status=pending");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await response.Content.ReadFromJsonAsync<BillListResponse>();
        list!.Data.Should().OnlyContain(b => b.Status == "Pending");
    }
}
