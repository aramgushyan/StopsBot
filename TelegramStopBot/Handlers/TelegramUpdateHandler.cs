using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Services.Interfaces;
using Telegram.Bot;
using Telegram.Bot.Types;
using Microsoft.Extensions.Logging;
using Telegram.Bot.Polling;
using TelegramStopBot.Handlers;
public class TelegramUpdateHandler : BackgroundService
{
    private readonly ITelegramBotClient _botClient;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TelegramUpdateHandler> _logger;
    private readonly IMetricsService _metricsService;

    public TelegramUpdateHandler(ITelegramBotClient botClient, IServiceScopeFactory scopeFactory, ILogger<TelegramUpdateHandler> logger, IMetricsService metricsService)
    {
        _botClient = botClient;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _metricsService = metricsService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogDebug("Начато прослушивание");

        var receiverOptions = new ReceiverOptions()
        {
            DropPendingUpdates = true,
        };

         _botClient.StartReceiving(
            updateHandler: HandleUpdateAsync,
            errorHandler: HandlePollingError,
            receiverOptions: receiverOptions,
            cancellationToken: stoppingToken
        );

            await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var exceptionHandler = scope.ServiceProvider.GetRequiredService<ExceptionHandler>();

        try
        {
            _logger.LogDebug("Определение типа обращения пользователя");
            if (update.Message is { } message)
            {
                var userId = message.From?.Id;
                if (userId.HasValue)
                    await _metricsService.RecordMessageAsync(userId.Value, ct);

                var messageHandler = scope.ServiceProvider.GetRequiredService<MessageHandler>();
                await messageHandler.HandleMessageAsync(message, ct);
            }
            else if (update.CallbackQuery is { } callbackQuery)
            {
                _metricsService.TrackUser(callbackQuery.From.Id);

                var callbackHandler = scope.ServiceProvider.GetRequiredService<CallbackHandler>();
                await callbackHandler.HandleCallbackAsync(callbackQuery, ct);
            }
            else if (update.InlineQuery is { } inlineQuery)
            {
                _metricsService.TrackUser(inlineQuery.From.Id);

                var inlineHandler = scope.ServiceProvider.GetRequiredService<InlineHandler>();
                await inlineHandler.HandleInlineQueryAsync(inlineQuery, ct);
            }
        }
        catch (Exception ex)
        {
            await exceptionHandler.HandleAsync(ex, update, ct);
        }
    }

    private Task HandlePollingError(ITelegramBotClient botClient, Exception exception, CancellationToken ct)
    {
        _logger.LogError(exception, "Ошибка сети или API Telegram (Polling Error)");

        return Task.CompletedTask;
    }
}