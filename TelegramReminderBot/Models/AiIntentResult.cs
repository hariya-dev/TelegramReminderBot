using Newtonsoft.Json;

namespace TelegramReminderBot.Models;

public class AiIntentResult
{
    [JsonProperty("intent")]
    public string Intent { get; set; } = string.Empty;
    
    [JsonProperty("title")]
    public string? Title { get; set; }
    
    [JsonProperty("datetime")]
    public DateTime? Datetime { get; set; }
    
    [JsonProperty("notify_before")]
    public int? NotifyBefore { get; set; }
    
    [JsonProperty("response")]
    public string? Response { get; set; } // AI's natural language response
    
    [JsonProperty("needs_clarification")]
    public bool NeedsClarification { get; set; } // true if AI needs more info
    
    [JsonProperty("clarification_question")]
    public string? ClarificationQuestion { get; set; } // What to ask user
    
    [JsonProperty("pending_action")]
    public string? PendingAction { get; set; } // What action is pending (create_event, delete_event, etc.)
    
    [JsonProperty("context_data")]
    public Dictionary<string, object>? ContextData { get; set; } // Store partial data
}
