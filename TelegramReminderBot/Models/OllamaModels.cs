using Newtonsoft.Json;

namespace TelegramReminderBot.Models;

public class OllamaChatRequest
{
    [JsonProperty("model")]
    public string Model { get; set; } = string.Empty;
    
    [JsonProperty("stream")]
    public bool Stream { get; set; } = false;
    
    [JsonProperty("messages")]
    public List<OllamaMessage> Messages { get; set; } = new();
}

public class OllamaMessage
{
    [JsonProperty("role")]
    public string Role { get; set; } = string.Empty;
    
    [JsonProperty("content")]
    public string Content { get; set; } = string.Empty;
}

public class OllamaChatResponse
{
    [JsonProperty("message")]
    public OllamaMessage? Message { get; set; }
}
