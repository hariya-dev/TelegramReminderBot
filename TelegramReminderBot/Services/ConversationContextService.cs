namespace TelegramReminderBot.Services;

public interface IConversationContextService
{
    ConversationContext? GetContext(long chatId);
    void SetContext(long chatId, ConversationContext context);
    void ClearContext(long chatId);
}

public class ConversationContext
{
    public string PendingAction { get; set; } = string.Empty;
    public Dictionary<string, object> Data { get; set; } = new();
    public DateTime LastActivity { get; set; } = DateTime.UtcNow;
    public int ClarificationStep { get; set; } = 0;
}

public class ConversationContextService : IConversationContextService
{
    private readonly Dictionary<long, ConversationContext> _contexts = new();
    private readonly ILogger<ConversationContextService> _logger;

    public ConversationContextService(ILogger<ConversationContextService> logger)
    {
        _logger = logger;
    }

    public ConversationContext? GetContext(long chatId)
    {
        if (_contexts.TryGetValue(chatId, out var context))
        {
            // Clear if older than 10 minutes
            if (DateTime.UtcNow - context.LastActivity > TimeSpan.FromMinutes(10))
            {
                _contexts.Remove(chatId);
                return null;
            }
            return context;
        }
        return null;
    }

    public void SetContext(long chatId, ConversationContext context)
    {
        context.LastActivity = DateTime.UtcNow;
        _contexts[chatId] = context;
    }

    public void ClearContext(long chatId)
    {
        _contexts.Remove(chatId);
    }
}
