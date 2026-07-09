namespace AssistantAPI.Infrastructure.Messaging.Messages;

/// <summary>Published to RabbitMQ when a scheduled alert becomes due.</summary>
public record AlertTriggeredMessage(Guid AlertId, string Message, DateTime TriggeredAt);
