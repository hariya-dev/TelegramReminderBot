namespace TelegramReminderBot.Services;

public class ReminderSchedulerService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ReminderSchedulerService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(60);

    public ReminderSchedulerService(IServiceProvider serviceProvider, ILogger<ReminderSchedulerService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Reminder Scheduler Service started");
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingNotificationsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing pending notifications");
            }
            
            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task ProcessPendingNotificationsAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var eventService = scope.ServiceProvider.GetRequiredService<IEventService>();
        var notificationService = scope.ServiceProvider.GetRequiredService<ITelegramNotificationService>();
        
        var pendingEvents = await eventService.GetPendingNotificationsAsync();
        
        foreach (var evt in pendingEvents)
        {
            _logger.LogInformation("Sending notification for event {Id}: {Title}", evt.Id, evt.Title);
            await notificationService.SendReminderAsync(evt);
            await eventService.MarkAsNotifiedAsync(evt.Id);
        }
    }
}
