namespace SofyFlix.Domain.DTOs.WebSocket;

public class ChatWebSocketMessageDTO
{
    public string Type { get; set; } = "chat_message";
    public string RoomId { get; set; } = string.Empty;
    public int MessageId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public bool IsSystemMessage { get; set; } = false;
}
