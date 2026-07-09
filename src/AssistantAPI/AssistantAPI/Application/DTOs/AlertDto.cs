namespace AssistantAPI.Application.DTOs;

public record CreateAlertRequest(string Message, DateTime TriggerAt);

public record AlertResponse(
    Guid Id,
    string Message,
    DateTime TriggerAt,
    string Status,
    DateTime? SentAt,
    DateTime CreatedAt);
