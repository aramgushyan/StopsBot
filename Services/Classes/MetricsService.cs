using Domain.Entities;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Services.Interfaces;
using System.Collections.Concurrent;
using System.Threading.Channels;

using static Services.Classes.PermTime;

namespace Services.Classes;

public class MetricsService : IMetricsService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MetricsService> _logger;
    private readonly Channel<RequestLog> _channel;

    private readonly ConcurrentDictionary<long, byte> _todayUsers = new();
    private long _todayRequests;
    private DateOnly _currentDate;

    public MetricsService(IServiceScopeFactory scopeFactory, ILogger<MetricsService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _currentDate = Today;

        _channel = Channel.CreateBounded<RequestLog>(new BoundedChannelOptions(500)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });
    }

    public async Task InitializeAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BusDbContext>();

            var _tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Yekaterinburg");
            var todayUtcStart = TimeZoneInfo.ConvertTimeToUtc(Now.Date, _tz);
            var tomorrowUtcStart = todayUtcStart.AddDays(1);

            // Считаем запросы за сегодня в БД
            var requests = await db.RequestLogs
                .Where(l => l.LoggedAt >= todayUtcStart && l.LoggedAt < tomorrowUtcStart && l.EventType == "message")
                .CountAsync(ct);

            // Получаем уникальных пользователей за сегодня в БД
            var users = await db.RequestLogs
                .Where(l => l.LoggedAt >= todayUtcStart && l.LoggedAt < tomorrowUtcStart)
                .Select(l => l.UserId)
                .Distinct()
                .ToListAsync(ct);

            Interlocked.Exchange(ref _todayRequests, requests);

            _todayUsers.Clear();
            foreach (var u in users)
            {
                _todayUsers.TryAdd(u, 0);
            }

            _logger.LogInformation("Метрики успешно восстановлены после перезапуска. Запросов за сегодня: {Requests}, уникальных пользователей: {Users}", requests, users.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при восстановлении метрик после перезапуска");
        }
    }

    public ChannelReader<RequestLog> Reader => _channel.Reader;

    public async Task RecordMessageAsync(long userId, CancellationToken ct)
    {
        if (Today != _currentDate)
        {
            await FlushTodayAsync(ct);
            _todayUsers.Clear();
            Interlocked.Exchange(ref _todayRequests, 0);
            _currentDate = Today;
        }

        Interlocked.Increment(ref _todayRequests);
        _todayUsers.TryAdd(userId, 0);

        await _channel.Writer.WriteAsync(new RequestLog
        {
            LoggedAt = DateTime.UtcNow,
            UserId = userId,
            EventType = "message"
        }, ct);
    }

    public void TrackUser(long userId)
    {
        _todayUsers.TryAdd(userId, 0);
    }

    public void LogEvent(long userId, string eventType, string? eventData = null)
    {
        _channel.Writer.TryWrite(new RequestLog
        {
            LoggedAt = DateTime.UtcNow,
            UserId = userId,
            EventType = eventType,
            EventData = eventData
        });
    }

    public DailyMetric GetTodayMetrics()
    {
        return new DailyMetric
        {
            Date = _currentDate,
            RequestCount = Interlocked.Read(ref _todayRequests),
            UniqueUserCount = _todayUsers.Count
        };
    }

    public async Task<List<DailyMetric>> GetRecentMetricsAsync(int days, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BusDbContext>();

        var from = _currentDate.AddDays(-days);

        var metrics = await db.DailyMetrics
            .Where(m => m.Date >= from && m.Date < _currentDate)
            .OrderByDescending(m => m.Date)
            .ToListAsync(ct);

        return metrics;
    }

    private async Task FlushTodayAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BusDbContext>();

            var today = _currentDate;
            var existing = await db.DailyMetrics.FindAsync(new object[] { today }, ct);

            var requests = Interlocked.Read(ref _todayRequests);
            var users = _todayUsers.Count;

            if (existing == null)
            {
                db.DailyMetrics.Add(new DailyMetric
                {
                    Date = today,
                    RequestCount = requests,
                    UniqueUserCount = users
                });
            }
            else
            {
                existing.RequestCount = requests;
                existing.UniqueUserCount = users;
            }

            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to flush daily metrics");
        }
    }
}
