using Microsoft.EntityFrameworkCore;
using TelegramReminderBot.Data;
using TelegramReminderBot.Models;

namespace TelegramReminderBot.Services;

public interface IEventService
{
    Task<Event> CreateEventAsync(string title, DateTime startTime, int notifyBefore);
    Task<Event?> GetEventByIdAsync(long id);
    Task<List<Event>> GetAllEventsAsync();
    Task<List<Event>> GetPendingNotificationsAsync();
    Task<Event?> GetNextEventAsync();
    Task<Event?> UpdateEventAsync(long id, string? title, DateTime? startTime, int? notifyBefore);
    Task<bool> DeleteEventAsync(long id);
    Task MarkAsNotifiedAsync(long id);
}

public class EventService : IEventService
{
    private readonly AppDbContext _context;
    private readonly ILogger<EventService> _logger;

    public EventService(AppDbContext context, ILogger<EventService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Event> CreateEventAsync(string title, DateTime startTime, int notifyBefore)
    {
        var evt = new Event
        {
            Title = title,
            StartTime = startTime,
            NotifyBefore = notifyBefore,
            IsNotified = false,
            CreatedAt = DateTime.UtcNow
        };
        
        _context.Events.Add(evt);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Created event: {Title} at {StartTime}", title, startTime);
        return evt;
    }

    public async Task<Event?> GetEventByIdAsync(long id)
    {
        return await _context.Events.FindAsync(id);
    }

    public async Task<List<Event>> GetAllEventsAsync()
    {
        return await _context.Events
            .OrderBy(e => e.StartTime)
            .ToListAsync();
    }

    public async Task<List<Event>> GetPendingNotificationsAsync()
    {
        var now = DateTime.Now;
        return await _context.Events
            .Where(e => !e.IsNotified && e.StartTime.AddMinutes(-e.NotifyBefore) <= now)
            .ToListAsync();
    }

    public async Task<Event?> GetNextEventAsync()
    {
        var now = DateTime.Now;
        return await _context.Events
            .Where(e => e.StartTime > now)
            .OrderBy(e => e.StartTime)
            .FirstOrDefaultAsync();
    }

    public async Task<Event?> UpdateEventAsync(long id, string? title, DateTime? startTime, int? notifyBefore)
    {
        var evt = await _context.Events.FindAsync(id);
        if (evt == null) return null;
        
        if (!string.IsNullOrEmpty(title)) evt.Title = title;
        if (startTime.HasValue) evt.StartTime = startTime.Value;
        if (notifyBefore.HasValue) evt.NotifyBefore = notifyBefore.Value;
        
        await _context.SaveChangesAsync();
        _logger.LogInformation("Updated event {Id}", id);
        return evt;
    }

    public async Task<bool> DeleteEventAsync(long id)
    {
        var evt = await _context.Events.FindAsync(id);
        if (evt == null) return false;
        
        _context.Events.Remove(evt);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Deleted event {Id}", id);
        return true;
    }

    public async Task MarkAsNotifiedAsync(long id)
    {
        var evt = await _context.Events.FindAsync(id);
        if (evt != null)
        {
            evt.IsNotified = true;
            await _context.SaveChangesAsync();
        }
    }
}
