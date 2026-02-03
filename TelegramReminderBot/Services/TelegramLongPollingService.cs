using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Polling;

namespace TelegramReminderBot.Services;

public class TelegramLongPollingService : BackgroundService
{
    private readonly ITelegramBotClient _botClient;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TelegramLongPollingService> _logger;

    public TelegramLongPollingService(
        ITelegramBotClient botClient,
        IServiceProvider serviceProvider,
        ILogger<TelegramLongPollingService> logger)
    {
        _botClient = botClient;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Telegram Long Polling Service started");

        var receiverOptions = new ReceiverOptions
        {
            AllowedUpdates = new[] { UpdateType.Message, UpdateType.CallbackQuery }
        };

        var updateHandler = new DefaultUpdateHandler(
            HandleUpdateAsync,
            HandleErrorAsync);

        _botClient.StartReceiving(
            updateHandler,
            receiverOptions,
            stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
    {
        if (update.Message?.Text == null)
            return;

        var messageText = update.Message.Text;
        var chatId = update.Message.Chat.Id;
        _logger.LogInformation("Received message: {Text}", messageText);

        using var scope = _serviceProvider.CreateScope();
        var ollamaService = scope.ServiceProvider.GetRequiredService<IOllamaService>();
        var eventService = scope.ServiceProvider.GetRequiredService<IEventService>();
        var conversationService = scope.ServiceProvider.GetRequiredService<IConversationContextService>();

        try
        {
            var context = conversationService.GetContext(chatId);
            var messageWithContext = BuildMessageWithContext(messageText, context);
            var intent = await ollamaService.ParseIntentAsync(messageWithContext);

            if (intent == null)
            {
                await botClient.SendTextMessageAsync(chatId, "Xin lỗi, tôi không hiểu. Vui lòng nói lại.", cancellationToken: cancellationToken);
                return;
            }

            if (!string.IsNullOrEmpty(intent.Response))
            {
                await botClient.SendTextMessageAsync(chatId, intent.Response, parseMode: ParseMode.Html, cancellationToken: cancellationToken);
            }

            await ProcessIntentWithContextAsync(botClient, chatId, intent, eventService, conversationService, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing message");
            await botClient.SendTextMessageAsync(chatId, "Có lỗi xảy ra. Vui lòng thử lại.", cancellationToken: cancellationToken);
        }
    }

    private string BuildMessageWithContext(string message, ConversationContext? context)
    {
        if (context == null) return message;
        var contextStr = $"Context: pending_action={context.PendingAction}";
        if (context.Data.ContainsKey("title")) contextStr += $", title={context.Data["title"]}";
        if (context.Data.ContainsKey("event_id")) contextStr += $", event_id={context.Data["event_id"]}";
        return $"{message}\n{contextStr}";
    }

    private async Task ProcessIntentWithContextAsync(ITelegramBotClient botClient, long chatId, Models.AiIntentResult intent, IEventService eventService, IConversationContextService conversationService, CancellationToken cancellationToken)
    {
        var intentType = intent.Intent.ToLower();

        switch (intentType)
        {
            case "chat":
            case "help":
            case "unknown":
                if (intent.NeedsClarification && !string.IsNullOrEmpty(intent.PendingAction))
                {
                    var ctx = new ConversationContext { PendingAction = intent.PendingAction, Data = intent.ContextData ?? new() };
                    if (!string.IsNullOrEmpty(intent.Title)) ctx.Data["title"] = intent.Title;
                    conversationService.SetContext(chatId, ctx);
                }
                break;

            case "cancel":
                conversationService.ClearContext(chatId);
                await botClient.SendTextMessageAsync(chatId, "Đã hủy thao tác.", cancellationToken: cancellationToken);
                break;

            case "create_event":
                await HandleCreateEventAsync(botClient, chatId, intent, eventService, conversationService, cancellationToken);
                break;

            case "confirm_delete":
                if (intent.NeedsClarification && !string.IsNullOrEmpty(intent.PendingAction))
                {
                    var ctx = new ConversationContext { PendingAction = intent.PendingAction, Data = intent.ContextData ?? new() };
                    conversationService.SetContext(chatId, ctx);
                }
                break;

            case "delete_event":
                await HandleDeleteEventAsync(botClient, chatId, intent, eventService, conversationService, cancellationToken);
                break;

            case "list_event":
                await HandleListEventsAsync(botClient, chatId, eventService, cancellationToken);
                break;

            case "query_next_event":
                await HandleQueryNextEventAsync(botClient, chatId, eventService, cancellationToken);
                break;
        }
    }

    private async Task HandleCreateEventAsync(ITelegramBotClient botClient, long chatId, Models.AiIntentResult intent, IEventService eventService, IConversationContextService conversationService, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(intent.Title) || !intent.Datetime.HasValue)
        {
            await botClient.SendTextMessageAsync(chatId, "Vui lòng cung cấp tiêu đề và thờ gian.", cancellationToken: cancellationToken);
            return;
        }

        var evt = await eventService.CreateEventAsync(intent.Title, intent.Datetime.Value, intent.NotifyBefore ?? 0);
        conversationService.ClearContext(chatId);

        var notifyText = evt.NotifyBefore > 0 ? $"\n⏰ Nhắc trước: {evt.NotifyBefore} phút" : "";
        await botClient.SendTextMessageAsync(chatId, $"✅ Đã tạo:\n<b>{evt.Title}</b>\n📅 {evt.StartTime:HH:mm} - {evt.StartTime:dd/MM/yyyy}{notifyText}", parseMode: ParseMode.Html, cancellationToken: cancellationToken);
    }

    private async Task HandleDeleteEventAsync(ITelegramBotClient botClient, long chatId, Models.AiIntentResult intent, IEventService eventService, IConversationContextService conversationService, CancellationToken cancellationToken)
    {
        var context = conversationService.GetContext(chatId);
        if (context?.Data.ContainsKey("event_id") == true)
        {
            var eventId = Convert.ToInt64(context.Data["event_id"]);
            await eventService.DeleteEventAsync(eventId);
            conversationService.ClearContext(chatId);
            return;
        }

        if (string.IsNullOrEmpty(intent.Title))
        {
            await botClient.SendTextMessageAsync(chatId, "Vui lòng cho biết tên sự kiện cần xóa.", cancellationToken: cancellationToken);
            return;
        }

        var allEvents = await eventService.GetAllEventsAsync();
        var matchingEvent = allEvents.FirstOrDefault(e => e.Title.Contains(intent.Title, StringComparison.OrdinalIgnoreCase));
        if (matchingEvent == null)
        {
            await botClient.SendTextMessageAsync(chatId, $"Không tìm thấy: {intent.Title}", cancellationToken: cancellationToken);
            return;
        }

        await eventService.DeleteEventAsync(matchingEvent.Id);
        conversationService.ClearContext(chatId);
        await botClient.SendTextMessageAsync(chatId, $"🗑️ Đã xóa: <b>{matchingEvent.Title}</b>", parseMode: ParseMode.Html, cancellationToken: cancellationToken);
    }

    private async Task HandleListEventsAsync(ITelegramBotClient botClient, long chatId, IEventService eventService, CancellationToken cancellationToken)
    {
        var events = await eventService.GetAllEventsAsync();
        if (!events.Any())
        {
            await botClient.SendTextMessageAsync(chatId, "📭 Chưa có sự kiện nào.", cancellationToken: cancellationToken);
            return;
        }

        var upcomingEvents = events.Where(e => e.StartTime > DateTime.Now && !e.IsNotified).Take(10).ToList();
        if (!upcomingEvents.Any())
        {
            await botClient.SendTextMessageAsync(chatId, "📭 Không có sự kiện sắp tới.", cancellationToken: cancellationToken);
            return;
        }

        var message = "📋 <b>Danh sách sự kiện:</b>\n\n";
        foreach (var e in upcomingEvents)
            message += $"• <b>{e.Title}</b>\n  📅 {e.StartTime:HH:mm} - {e.StartTime:dd/MM/yyyy}\n\n";
        await botClient.SendTextMessageAsync(chatId, message, parseMode: ParseMode.Html, cancellationToken: cancellationToken);
    }

    private async Task HandleQueryNextEventAsync(ITelegramBotClient botClient, long chatId, IEventService eventService, CancellationToken cancellationToken)
    {
        var nextEvent = await eventService.GetNextEventAsync();
        if (nextEvent == null)
        {
            await botClient.SendTextMessageAsync(chatId, "📭 Chưa có sự kiện sắp tới.", cancellationToken: cancellationToken);
            return;
        }
        await botClient.SendTextMessageAsync(chatId, $"⏰ <b>Sự kiện tiếp theo:</b>\n<b>{nextEvent.Title}</b>\n📅 {nextEvent.StartTime:HH:mm} - {nextEvent.StartTime:dd/MM/yyyy}", parseMode: ParseMode.Html, cancellationToken: cancellationToken);
    }

    private Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Telegram Bot Error");
        return Task.CompletedTask;
    }
}
