using Microsoft.AspNetCore.Mvc;
using Telegram.Bot.Types;
using TelegramReminderBot.Services;

namespace TelegramReminderBot.Controllers;

[ApiController]
[Route("telegram")]
public class TelegramController : ControllerBase
{
    private readonly IOllamaService _ollamaService;
    private readonly IEventService _eventService;
    private readonly ITelegramNotificationService _notificationService;
    private readonly ILogger<TelegramController> _logger;

    public TelegramController(
        IOllamaService ollamaService,
        IEventService eventService,
        ITelegramNotificationService notificationService,
        ILogger<TelegramController> logger)
    {
        _ollamaService = ollamaService;
        _eventService = eventService;
        _notificationService = notificationService;
        _logger = logger;
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook([FromBody] Update update)
    {
        if (update.Message?.Text == null)
        {
            return Ok();
        }

        var text = update.Message.Text;
        _logger.LogInformation("Received message: {Text}", text);

        try
        {
            var intent = await _ollamaService.ParseIntentAsync(text);
            
            if (intent == null)
            {
                await _notificationService.SendMessageAsync("Xin loi, toi khong hieu. Vui long noi lai.");
                return Ok();
            }

            await ProcessIntentAsync(intent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing message");
            await _notificationService.SendMessageAsync("Co loi xay ra. Vui long thu lai.");
        }

        return Ok();
    }

    private async Task ProcessIntentAsync(Models.AiIntentResult intent)
    {
        switch (intent.Intent.ToLower())
        {
            case "create_event":
                await HandleCreateEventAsync(intent);
                break;
            case "list_event":
                await HandleListEventsAsync();
                break;
            case "query_next_event":
                await HandleQueryNextEventAsync();
                break;
            case "delete_event":
                await HandleDeleteEventAsync(intent);
                break;
            default:
                await _notificationService.SendMessageAsync("Xin loi, toi khong hieu yeu cau nay.");
                break;
        }
    }

    private async Task HandleCreateEventAsync(Models.AiIntentResult intent)
    {
        if (string.IsNullOrEmpty(intent.Title) || !intent.Datetime.HasValue)
        {
            await _notificationService.SendMessageAsync("Vui long cung cap tieu de va thoi gian cho su kien.");
            return;
        }

        var evt = await _eventService.CreateEventAsync(
            intent.Title,
            intent.Datetime.Value,
            intent.NotifyBefore ?? 0);

        var notifyText = evt.NotifyBefore > 0 ? $"\nNhac truoc: {evt.NotifyBefore} phut" : "";
        await _notificationService.SendMessageAsync(
            $"Da tao su kien:\n<b>{evt.Title}</b>\n {evt.StartTime:HH:mm} - {evt.StartTime:dd/MM/yyyy}{notifyText}");
    }

    private async Task HandleListEventsAsync()
    {
        var events = await _eventService.GetAllEventsAsync();
        
        if (!events.Any())
        {
            await _notificationService.SendMessageAsync("Ban chua co su kien nao.");
            return;
        }

        var upcomingEvents = events.Where(e => e.StartTime > DateTime.Now && !e.IsNotified).Take(10).ToList();
        
        if (!upcomingEvents.Any())
        {
            await _notificationService.SendMessageAsync("Khong co su kien sap toi.");
            return;
        }

        var message = "Danh sach su kien sap toi:\n\n";
        foreach (var evt in upcomingEvents)
        {
            message += $" <b>{evt.Title}</b>\n   {evt.StartTime:HH:mm} - {evt.StartTime:dd/MM/yyyy}\n\n";
        }

        await _notificationService.SendMessageAsync(message);
    }

    private async Task HandleQueryNextEventAsync()
    {
        var evt = await _eventService.GetNextEventAsync();
        
        if (evt == null)
        {
            await _notificationService.SendMessageAsync("Ban chua co su kien nao sap toi.");
            return;
        }

        await _notificationService.SendMessageAsync(
            $"Su kien tiep theo:\n<b>{evt.Title}</b>\n {evt.StartTime:HH:mm} - {evt.StartTime:dd/MM/yyyy}");
    }

    private async Task HandleDeleteEventAsync(Models.AiIntentResult intent)
    {
        // For simplicity, this requires title match
        if (string.IsNullOrEmpty(intent.Title))
        {
            await _notificationService.SendMessageAsync("Vui long cho biet ten su kien can xoa.");
            return;
        }

        var events = await _eventService.GetAllEventsAsync();
        var matchingEvent = events.FirstOrDefault(e => 
            e.Title.Contains(intent.Title, StringComparison.OrdinalIgnoreCase));

        if (matchingEvent == null)
        {
            await _notificationService.SendMessageAsync($"Khong tim thay su kien: {intent.Title}");
            return;
        }

        await _eventService.DeleteEventAsync(matchingEvent.Id);
        await _notificationService.SendMessageAsync($"Da xoa su kien: {matchingEvent.Title}");
    }
}
