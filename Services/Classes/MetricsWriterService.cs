using Domain.Entities;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;

namespace Services.Classes;

public class MetricsWriterService : BackgroundService
{
    private readonly ChannelReader<RequestLog> _reader;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MetricsWriterService> _logger;

    public MetricsWriterService(MetricsService metrics, IServiceScopeFactory scopeFactory, ILogger<MetricsWriterService> logger)
    {
        _reader = metrics.Reader;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var buffer = new List<RequestLog>(100);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!await _reader.WaitToReadAsync(stoppingToken))
                    break;

                buffer.Clear();

                while (buffer.Count < 100 && _reader.TryRead(out var item))
                {
                    buffer.Add(item);
                }

                if (buffer.Count > 0)
                {
                    await WriteBatchAsync(buffer, stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Metrics writer failed");
            }
        }

        var remaining = new List<RequestLog>(100);
        while (_reader.TryRead(out var item))
        {
            remaining.Add(item);
        }
        if (remaining.Count > 0)
        {
            await WriteBatchAsync(remaining, CancellationToken.None);
        }
    }

    private async Task WriteBatchAsync(List<RequestLog> batch, CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BusDbContext>();

            db.RequestLogs.AddRange(batch);
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write {Count} log entries", batch.Count);
        }
    }
}
