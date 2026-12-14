using System.Security.Claims;
using System.Text.Json;
using VeterinaryClinic.DTOs;

namespace VeterinaryClinic.Services
{
    public class ChatHistoryService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        private const int MaxMessages = 20;

        public ChatHistoryService(
            IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private string GetSessionKey()
        {
            var userId = _httpContextAccessor.HttpContext?
                .User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                throw new UnauthorizedAccessException(
                    "Kullanıcı oturumu bulunamadı.");
            }

            return $"AssistantHistory_{userId}";
        }

        public List<ChatMessageDto> GetHistory()
        {
            var session = _httpContextAccessor.HttpContext!.Session;

            var json = session.GetString(GetSessionKey());

            if (string.IsNullOrEmpty(json))
            {
                return new List<ChatMessageDto>();
            }

            return JsonSerializer
                .Deserialize<List<ChatMessageDto>>(json)
                ?? new List<ChatMessageDto>();
        }

        public void AddMessage(string role, string content)
        {
            var history = GetHistory();

            history.Add(new ChatMessageDto
            {
                Role = role,
                Content = content
            });

            if (history.Count > MaxMessages)
            {
                history = history.TakeLast(MaxMessages).ToList();
            }

            var json = JsonSerializer.Serialize(history);

            _httpContextAccessor.HttpContext!.Session
                .SetString(GetSessionKey(), json);
        }

        public void ClearHistory()
        {
            _httpContextAccessor.HttpContext!.Session
                .Remove(GetSessionKey());
        }
    }
}