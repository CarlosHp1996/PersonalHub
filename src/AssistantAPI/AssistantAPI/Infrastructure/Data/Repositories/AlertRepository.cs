using AssistantAPI.Domain.Entities;
using AssistantAPI.Domain.Enums;
using AssistantAPI.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AssistantAPI.Infrastructure.Data.Repositories;

public class AlertRepository : IAlertRepository
{
    private readonly AppDbContext _dbContext;

    public AlertRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IEnumerable<Alert>> GetUpcomingAsync()
    {
        return await _dbContext.Alerts
            .AsNoTracking()
            .Where(a => a.Status == AlertStatus.Scheduled)
            .OrderBy(a => a.TriggerAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Alert>> GetDueAsync(DateTime now)
    {
        return await _dbContext.Alerts
            .Where(a => a.Status == AlertStatus.Scheduled && a.TriggerAt <= now)
            .ToListAsync();
    }

    public async Task<Alert?> GetByIdAsync(Guid id)
    {
        return await _dbContext.Alerts.FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<Alert> CreateAsync(Alert alert)
    {
        _dbContext.Alerts.Add(alert);
        await _dbContext.SaveChangesAsync();
        return alert;
    }

    public async Task<Alert> UpdateAsync(Alert alert)
    {
        _dbContext.Alerts.Update(alert);
        await _dbContext.SaveChangesAsync();
        return alert;
    }

    public async Task<bool> CancelAsync(Guid id)
    {
        var alert = await _dbContext.Alerts.FirstOrDefaultAsync(a => a.Id == id);
        if (alert is null)
            return false;

        alert.Cancel();
        await _dbContext.SaveChangesAsync();
        return true;
    }
}
