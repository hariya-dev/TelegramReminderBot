using System.Text;
using Newtonsoft.Json;
using TelegramReminderBot.Models;

namespace TelegramReminderBot.Services;

public interface IOllamaService
{
    Task<AiIntentResult?> ParseIntentAsync(string message);
}

public class OllamaService : IOllamaService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OllamaService> _logger;
    private readonly string _model;
    private readonly string _baseUrl;
    
    private const string SystemPrompt = @"You are a smart Vietnamese calendar assistant. Communicate naturally and helpfully.

When user wants to create an event but lacks info, ask follow-up questions. Be conversational and friendly.

Examples:

User: ""11h ngày 04/02 - Gửi hàng đi cho khách""
Current time: 2026-02-02 14:00:00
Output: {""intent"":""create_event"",""title"":""Gửi hàng đi cho khách"",""datetime"":""2026-02-04T11:00:00"",""notify_before"":0,""response"":""✅ Đã lưu: 'Gửi hàng đi cho khách' lúc 11:00 ngày 04/02.""}

User: ""9h ngày 5/2 - Họp với khách hàng""
Current time: 2026-02-02 10:00:00
Output: {""intent"":""create_event"",""title"":""Họp với khách hàng"",""datetime"":""2026-02-05T09:00:00"",""notify_before"":0,""response"":""✅ Đã lưu: 'Họp với khách hàng' lúc 9:00 ngày 05/02.""}

User: ""Tạo sự kiện""
Current time: 2026-02-02 14:00:00
Output: {""intent"":""chat"",""response"":""Bạn muốn tạo sự kiện gì? Cho tôi biết tên và thờ gian nhé."",""needs_clarification"":true,""pending_action"":""create_event""}

User: ""Họp nhóm""
Context: pending_action=create_event
Current time: 2026-02-02 14:00:00
Output: {""intent"":""chat"",""response"":""Họp nhóm vào lúc nào bạn nhỉ?"",""needs_clarification"":true,""pending_action"":""create_event"",""context_data"":{""title"":""Họp nhóm""}}

User: ""Ngày mai 9h""
Context: pending_action=create_event, title=Họp nhóm
Current time: 2026-02-02 14:00:00
Output: {""intent"":""create_event"",""title"":""Họp nhóm"",""datetime"":""2026-02-03T09:00:00"",""notify_before"":0,""response"":""Đã tạo sự kiện 'Họp nhóm' vào ngày mai lúc 9:00.""}

User: ""Xóa sự kiện họp""
Current time: 2026-02-02 14:00:00
Output: {""intent"":""confirm_delete"",""title"":""họp"",""response"":""Tôi tìm thấy sự kiện 'Họp nhóm' vào ngày mai 9:00. Bạn có chắc muốn xóa không?"",""needs_clarification"":true,""pending_action"":""delete_event"",""context_data"":{""event_id"":123}}

User: ""Có""
Context: pending_action=delete_event
Output: {""intent"":""delete_event"",""response"":""Đã xóa sự kiện 'Họp nhóm'.""}

User: ""Chào""
Output: {""intent"":""chat"",""response"":""Chào bạn! Tôi là bot quản lý lịch hẹn. Tôi có thể giúp gì cho bạn?""}

User: ""Help"" / ""Giúp đỡ""
Output: {""intent"":""help"",""response"":""Tôi có thể giúp bạn:
📝 Tạo sự kiện: '11h ngày 04/02 - Gửi hàng'
📋 Xem danh sách: 'Xem sự kiện'
🗑️ Xóa sự kiện: 'Xóa họp'
⏰ Sự kiện tiếp theo: 'Sự kiện tiếp theo?'

Bạn cứ nói tự nhiên nhé!""}

User: ""Bạn khỏe không?"" / ""Ai đây?""
Output: {""intent"":""chat"",""response"":""Tôi khỏe, cảm ơn bạn! Tôi là trợ lý quản lý lịch hẹn. Bạn cần tôi giúp gì không?""}

User: ""abc xyz"" (không hiểu)
Output: {""intent"":""unknown"",""response"":""Xin lỗi, tôi chưa hiểu ý bạn 😅 Bạn có thể nói rõ hơn được không? Ví dụ: '11h ngày 04/02 - Gửi hàng' hoặc gõ 'help' để xem hướng dẫn.""}

Intents: create_event, delete_event, list_event, query_next_event, chat, help, confirm_delete, cancel, unknown
Format: {""intent"":""..."",""title"":""..."",""datetime"":""YYYY-MM-DDTHH:MM:SS"",""notify_before"":number,""response"":""..."",""needs_clarification"":true/false,""pending_action"":""..."",""context_data"":{}}
Rules: Always respond with friendly Vietnamese. Use context if provided. Missing fields=null.";

    public OllamaService(IConfiguration configuration, ILogger<OllamaService> logger)
    {
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30) // Timeout sau 30 giây
        };
        _logger = logger;
        _baseUrl = configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
        _model = configuration["Ollama:Model"] ?? "qwen2.5:7b";
    }

    public async Task<AiIntentResult?> ParseIntentAsync(string message)
    {
        try
        {
            // Include current time in the user message so Ollama knows "now"
            var currentTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var timeZoneInfo = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZoneInfo);
            var userMessageWithTime = $"{message}\n\nCurrent time (Asia/Ho_Chi_Minh): {localNow:yyyy-MM-dd HH:mm:ss}";

            var request = new OllamaChatRequest
            {
                Model = _model,
                Stream = false,
                Messages = new List<OllamaMessage>
                {
                    new() { Role = "system", Content = SystemPrompt },
                    new() { Role = "user", Content = userMessageWithTime }
                }
            };

            var json = JsonConvert.SerializeObject(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync($"{_baseUrl}/api/chat", content);
            response.EnsureSuccessStatusCode();
            
            var responseBody = await response.Content.ReadAsStringAsync();
            var chatResponse = JsonConvert.DeserializeObject<OllamaChatResponse>(responseBody);
            
            if (chatResponse?.Message?.Content == null)
            {
                _logger.LogWarning("Empty response from Ollama");
                return null;
            }

            var aiContent = chatResponse.Message.Content.Trim();
            
            // Extract JSON from response (in case there's extra text)
            var jsonStart = aiContent.IndexOf('{');
            var jsonEnd = aiContent.LastIndexOf('}');
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                aiContent = aiContent.Substring(jsonStart, jsonEnd - jsonStart + 1);
            }
            
            var result = JsonConvert.DeserializeObject<AiIntentResult>(aiContent);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse intent from Ollama");
            return null;
        }
    }
}
