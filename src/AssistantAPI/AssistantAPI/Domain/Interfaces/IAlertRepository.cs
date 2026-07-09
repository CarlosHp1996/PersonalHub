using AssistantAPI.Domain.Entities;

namespace AssistantAPI.Domain.Interfaces;

public interface IAlertRepository
{
    /// <summary>Scheduled (not yet sent/cancelled) alerts, ordered by trigger time.</summary>
    Task<IEnumerable<Alert>> GetUpcomingAsync();

    /// <summary>Scheduled alerts whose trigger time is at or before <paramref name="now"/>.</summary>
    Task<IEnumerable<Alert>> GetDueAsync(DateTime now);

    Task<Alert?> GetByIdAsync(Guid id);
    Task<Alert> CreateAsync(Alert alert);
    Task<Alert> UpdateAsync(Alert alert);
    Task<bool> CancelAsync(Guid id);
}
