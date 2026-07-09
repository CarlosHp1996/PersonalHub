using AssistantAPI.Application.DTOs;
using AssistantAPI.Application.Services;
using FluentValidation;

namespace AssistantAPI.Api.Endpoints;

public static class AlertEndpoints
{
    public static void MapAlertEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/alerts").WithTags("Alerts");

        group.MapGet("/", async (IAlertService svc) =>
            Results.Ok(await svc.GetUpcomingAsync()));

        group.MapPost("/", async (IAlertService svc, IValidator<CreateAlertRequest> validator,
            CreateAlertRequest request) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());
            var alert = await svc.CreateAsync(request);
            return Results.Created($"/api/alerts/{alert.Id}", alert);
        });

        group.MapDelete("/{id:guid}", async (IAlertService svc, Guid id) =>
        {
            var cancelled = await svc.CancelAsync(id);
            return cancelled ? Results.NoContent() : Results.NotFound();
        });
    }
}
