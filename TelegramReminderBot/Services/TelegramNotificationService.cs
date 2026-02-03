using Telegram.Bot;
using Telegram.Bot.Types.Enums;
using TelegramReminderBot.Models;

namespace TelegramReminderBot.Services;

public interface ITelegramNotificationService
{
    Task SendReminderAsync(Event evt);
    Task SendMessageAsync(string message);
}

public class TelegramNotificationService : ITelegramNotificationService
{
    private readonly ITelegramBotClient _botClient;
    private readonly long _chatId;
    private readonly ILogger<TelegramNotificationService> _logger;

    public TelegramNotificationService(IConfiguration configuration, ILogger<TelegramNotificationService> logger)
    {
        var botToken = configuration["Telegram:BotToken"] 
            ?? throw new InvalidOperationException("Telegram:BotToken not configured");
        var chatIdStr = configuration["Telegram:ChatId"]
            ?? throw new InvalidOperationException("Telegram:ChatId not configured");
        
        _botClient = new TelegramBotClient(botToken);
        _chatId = long.Parse(chatIdStr);
        _logger = logger;
    }

    public async Task SendReminderAsync(Event evt)
    {
        var message = $"Nhac viec:\n{evt.Title}\n {evt.StartTime:HH:mm} - {evt.StartTime:dd/MM/yyyy}";
        await SendMessageAsync(message);
        _logger.LogInformation("Sent reminder for event {Id}: {Title}", evt.Id, evt.Title);
    }

    public async Task SendMessageAsync(string message)
    {
        try
        {
            await _botClient.SendTextMessageAsync(_chatId, message, parseMode: ParseMode.Html);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send Telegram message");
        }
    }
}
