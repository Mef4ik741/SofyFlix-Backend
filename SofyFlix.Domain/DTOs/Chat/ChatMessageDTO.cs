namespace SofyFlix.Domain.DTOs.Chat;

public class ChatMessageDTO
{
    public int Id { get; set; }
    public string RoomId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public bool IsSystemMessage { get; set; } = false;
}
