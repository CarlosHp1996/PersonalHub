using AssistantAPI.Domain.Enums;

namespace AssistantAPI.Domain.Entities;

public class Alert
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Message { get; set; } = string.Empty;
    public DateTime TriggerAt { get; set; }
    public AlertStatus Status { get; set; } = AlertStatus.Scheduled;
    public DateTime? SentAt { get; set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public void MarkAsSent()
    {
        Status = AlertStatus.Sent;
        SentAt = DateTime.UtcNow;
    }

    public void Cancel()
    {
        Status = AlertStatus.Cancelled;
    }
}
