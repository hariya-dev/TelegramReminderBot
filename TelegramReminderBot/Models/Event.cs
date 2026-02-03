namespace TelegramReminderBot.Models;

public class Event
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public int NotifyBefore { get; set; }
    public bool IsNotified { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
