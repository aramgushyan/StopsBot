using Domain.Entities;

namespace Services.Interfaces;

public interface IMetricsService
{
    Task InitializeAsync(CancellationToken ct);
    Task RecordMessageAsync(long userId, CancellationToken ct);
    void TrackUser(long userId);
    void LogEvent(long userId, string eventType, string? eventData = null);
    DailyMetric GetTodayMetrics();
    Task<List<DailyMetric>> GetRecentMetricsAsync(int days, CancellationToken ct);
}
